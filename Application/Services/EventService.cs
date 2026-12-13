using Application.Abstractions.Caching;
using Application.Abstractions.Persistence;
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

    public Task<EventDetailsDto> GetDetailsAsync(int id, CancellationToken cancellationToken = default) =>
        // A missing event throws inside the factory, so "not found" is never cached.
        cache.GetOrCreateAsync(
            CacheKeys.EventDetails(id),
            async ct => await eventRepository.GetDetailsAsync(id, ct) ?? throw NotFoundException.For("Event"),
            CacheKeys.EventDetailsExpiration,
            [CacheKeys.EventTag(id)],
            cancellationToken);

    public async Task<EventDto> CreateAsync(CreateEventDto dto, CancellationToken cancellationToken = default)
    {
        var categories = await LoadReferencesAsync(dto, cancellationToken);
        var eventEntity = new Event
        {
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            VenueId = dto.VenueId,
            OrganizerId = dto.OrganizerId,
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
        if (eventEntity.Status != EventStatus.Draft)
        {
            throw new ConflictException("Only draft events can be edited.");
        }

        var categories = await LoadReferencesAsync(dto, cancellationToken);
        eventEntity.Title = dto.Title.Trim();
        eventEntity.Description = dto.Description?.Trim();
        eventEntity.StartDate = dto.StartDate;
        eventEntity.EndDate = dto.EndDate;
        eventEntity.VenueId = dto.VenueId;
        eventEntity.OrganizerId = dto.OrganizerId;
        eventEntity.Categories = categories;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync(CacheKeys.EventTag(id), cancellationToken);
    }

    public async Task PublishAsync(int id, CancellationToken cancellationToken = default)
    {
        var eventEntity = await eventRepository.GetWithTicketTypesAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Event");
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
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var eventEntity = await eventRepository.GetByIdAsync(id, ct)
                ?? throw NotFoundException.For("Event");
            if (eventEntity.Status == EventStatus.Cancelled)
            {
                throw new ConflictException("Event is already cancelled.");
            }

            // Release all reserved and sold tickets of the event.
            var orders = await orderRepository.GetActiveForEventAsync(id, ct);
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
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var eventEntity = await eventRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Event");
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
        var attendee = await attendeeRepository.GetByIdAsync(dto.AttendeeId, cancellationToken)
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

    private async Task<List<Category>> LoadReferencesAsync(CreateEventDto dto, CancellationToken cancellationToken)
    {
        if (!await venueRepository.ExistsAsync(dto.VenueId, cancellationToken))
        {
            throw new BadRequestException("Venue does not exist.");
        }
        if (!await organizerRepository.ExistsAsync(dto.OrganizerId, cancellationToken))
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
