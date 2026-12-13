using Application.Abstractions.Caching;
using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappings;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class EventService(
    IEventRepository eventRepository,
    IVenueRepository venueRepository,
    IOrganizerRepository organizerRepository,
    ICategoryRepository categoryRepository,
    ITicketTypeRepository ticketTypeRepository,
    IReviewRepository reviewRepository,
    ITicketRepository ticketRepository,
    IAttendeeRepository attendeeRepository,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    ICacheService cache,
    ICurrentUser currentUser,
    IEmailService emailService,
    TimeProvider timeProvider) : IEventService
{
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public Task<PagedResponse<EventDto>> GetCatalogAsync(EventQueryParameters parameters, CancellationToken cancellationToken = default) =>
        cache.GetOrCreateAsync(
            CacheKeys.EventCatalog(parameters.ToCacheKey()),
            ct => eventRepository.GetPublishedPagedAsync(parameters, ct),
            CacheKeys.EventCatalogExpiration,
            [CacheKeys.EventCatalogTag],
            cancellationToken);

    public async Task<EventDetailsDto> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        // A missing event throws inside the factory, so "not found" is never cached.
        var details = await cache.GetOrCreateAsync(
            CacheKeys.EventDetails(id),
            async ct => await eventRepository.GetDetailsAsync(id, ct) ?? throw NotFoundException.For("Event"),
            CacheKeys.EventDetailsExpiration,
            [CacheKeys.EventTag(id)],
            cancellationToken);

        // Drafts are visible only to their organizer and admins.
        if (details.Status == EventStatus.Draft && !currentUser.CanManageEvent(details.OrganizerId))
        {
            throw NotFoundException.For("Event");
        }

        return details;
    }

    public async Task<EventDto> CreateAsync(CreateEventDto dto, CancellationToken cancellationToken = default)
    {
        var organizerId = ResolveOrganizerId(dto);
        var categories = await LoadReferencesAsync(dto, organizerId, cancellationToken);
        var eventEntity = new Event
        {
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            VenueId = dto.VenueId,
            OrganizerId = organizerId,
            Status = EventStatus.Draft,
            Categories = categories
        };
        eventRepository.Add(eventEntity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await eventRepository.GetSummaryAsync(eventEntity.Id, cancellationToken)
            ?? throw new InvalidOperationException("Created event was not found.");
    }

    public async Task UpdateAsync(int id, UpdateEventDto dto, CancellationToken cancellationToken = default)
    {
        var eventEntity = await eventRepository.GetWithCategoriesAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Event");
        currentUser.EnsureCanManageEvent(eventEntity.OrganizerId);
        if (eventEntity.Status != EventStatus.Draft)
        {
            throw new ConflictException("Only draft events can be edited.");
        }

        var organizerId = currentUser.IsAdmin ? dto.OrganizerId ?? eventEntity.OrganizerId : eventEntity.OrganizerId;
        var categories = await LoadReferencesAsync(dto, organizerId, cancellationToken);
        eventEntity.Title = dto.Title.Trim();
        eventEntity.Description = dto.Description?.Trim();
        eventEntity.StartDate = dto.StartDate;
        eventEntity.EndDate = dto.EndDate;
        eventEntity.VenueId = dto.VenueId;
        eventEntity.OrganizerId = organizerId;
        eventEntity.Categories = categories;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync(CacheKeys.EventTag(id), cancellationToken);
    }

    public async Task PublishAsync(int id, CancellationToken cancellationToken = default)
    {
        var eventEntity = await eventRepository.GetWithTicketTypesAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Event");
        currentUser.EnsureCanManageEvent(eventEntity.OrganizerId);
        if (eventEntity.Status != EventStatus.Draft || eventEntity.TicketTypes.Count == 0)
        {
            throw new ConflictException("Only a draft event with ticket types can be published.");
        }
        if (eventEntity.StartDate <= UtcNow)
        {
            throw new ConflictException("An event that has already started cannot be published.");
        }

        eventEntity.Status = EventStatus.Published;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await InvalidateEventAsync(id, cancellationToken);
    }

    public async Task CancelAsync(int id, CancellationToken cancellationToken = default)
    {
        var notifications = new List<(string Email, string Name, int OrderId, decimal Refund)>();
        var title = string.Empty;
        var startDate = default(DateTime);
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var eventEntity = await eventRepository.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Event");
            currentUser.EnsureCanManageEvent(eventEntity.OrganizerId);
            if (eventEntity.Status == EventStatus.Cancelled)
            {
                throw new ConflictException("Event is already cancelled.");
            }

            // Release all reserved and sold tickets of the event.
            var orders = await orderRepository.GetActiveForEventAsync(id, ct);
            notifications = orders
                .Select(order => (order.Attendee.Email, order.Attendee.FullName, order.Id,
                    order.Status == OrderStatus.Paid ? order.TotalAmount : 0m))
                .ToList();
            title = eventEntity.Title;
            startDate = eventEntity.StartDate;
            foreach (var order in orders)
            {
                order.Status = OrderStatus.Cancelled;
                foreach (var ticket in order.Tickets)
                {
                    ticket.TicketType.SoldCount--;
                }
            }

            eventEntity.Status = EventStatus.Cancelled;
            await unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);
        await InvalidateEventAsync(id, cancellationToken);

        // Emails are sent only after the transaction committed (never for a rolled-back cancellation).
        foreach (var (email, name, orderId, refund) in notifications)
        {
            await emailService.SendEventCancelledAsync(email, name, title, startDate, orderId, refund, cancellationToken);
        }
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var eventEntity = await eventRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Event");
        currentUser.EnsureCanManageEvent(eventEntity.OrganizerId);
        if (await eventRepository.HasActiveOrdersAsync(id, cancellationToken))
        {
            throw new ConflictException("Event has active orders. Cancel the event instead of deleting it.");
        }

        eventEntity.IsDeleted = true;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await InvalidateEventAsync(id, cancellationToken);
    }

    public async Task<TicketTypeDto> AddTicketTypeAsync(int eventId, CreateTicketTypeDto dto, CancellationToken cancellationToken = default)
    {
        var eventEntity = await eventRepository.GetByIdAsync(eventId, cancellationToken)
            ?? throw NotFoundException.For("Event");
        currentUser.EnsureCanManageEvent(eventEntity.OrganizerId);
        if (eventEntity.Status == EventStatus.Cancelled)
        {
            throw new ConflictException("Ticket types cannot be added to a cancelled event.");
        }

        var name = dto.Name.Trim();
        if (await ticketTypeRepository.NameExistsAsync(eventId, name, cancellationToken))
        {
            throw new ConflictException("A ticket type with this name already exists for the event.");
        }

        var ticketType = new TicketType
        {
            EventId = eventId,
            Name = name,
            Price = dto.Price,
            Quantity = dto.Quantity
        };
        ticketTypeRepository.Add(ticketType);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await InvalidateEventAsync(eventId, cancellationToken);
        return ticketType.ToDto();
    }

    public async Task<PagedResponse<ReviewDto>> GetReviewsAsync(int eventId, PageRequest pageRequest, CancellationToken cancellationToken = default)
    {
        if (!await eventRepository.ExistsAsync(eventId, cancellationToken))
        {
            throw NotFoundException.For("Event");
        }

        return await reviewRepository.GetByEventPagedAsync(eventId, pageRequest, cancellationToken);
    }

    public async Task<ReviewDto> AddReviewAsync(int eventId, CreateReviewDto dto, CancellationToken cancellationToken = default)
    {
        var eventEntity = await eventRepository.GetByIdAsync(eventId, cancellationToken)
            ?? throw NotFoundException.For("Event");
        var attendee = await attendeeRepository.GetByIdAsync(currentUser.RequireAttendeeId(), cancellationToken)
            ?? throw NotFoundException.For("Attendee");
        if (eventEntity.EndDate >= UtcNow)
        {
            throw new ConflictException("Reviews are available after the event ends.");
        }
        if (!await ticketRepository.HasCheckedInTicketAsync(attendee.Id, eventId, cancellationToken))
        {
            throw new ConflictException("A checked-in ticket is required to review this event.");
        }
        if (await reviewRepository.ExistsAsync(eventId, attendee.Id, cancellationToken))
        {
            throw new ConflictException("You have already reviewed this event.");
        }

        var review = new Review
        {
            EventId = eventId,
            AttendeeId = attendee.Id,
            Rating = dto.Rating,
            Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
            CreatedAt = UtcNow
        };
        reviewRepository.Add(review);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync(CacheKeys.EventTag(eventId), cancellationToken);
        return review.ToDto(attendee.FullName);
    }

    /// <summary>Organizers create events for their own company; admins must choose the organizer.</summary>
    private int ResolveOrganizerId(CreateEventDto dto)
    {
        if (currentUser.IsAdmin)
        {
            return dto.OrganizerId ?? throw new BadRequestException("OrganizerId is required.");
        }

        return currentUser.OrganizerId ?? throw new ForbiddenException("Only organizers and admins can create events.");
    }

    private async Task<List<Category>> LoadReferencesAsync(CreateEventDto dto, int organizerId, CancellationToken cancellationToken)
    {
        if (!await venueRepository.ExistsAsync(dto.VenueId, cancellationToken))
        {
            throw new BadRequestException("Venue does not exist.");
        }
        if (!await organizerRepository.ExistsAsync(organizerId, cancellationToken))
        {
            throw new BadRequestException("Organizer does not exist.");
        }

        var categoryIds = dto.CategoryIds.Distinct().ToList();
        var categories = await categoryRepository.GetByIdsAsync(categoryIds, cancellationToken);
        if (categories.Count != categoryIds.Count)
        {
            throw new BadRequestException("One or more categories do not exist.");
        }

        return categories;
    }

    private async Task InvalidateEventAsync(int eventId, CancellationToken cancellationToken)
    {
        await cache.RemoveByTagAsync(CacheKeys.EventTag(eventId), cancellationToken);
        await cache.RemoveByTagAsync(CacheKeys.EventCatalogTag, cancellationToken);
    }
}
