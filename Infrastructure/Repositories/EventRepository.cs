using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class EventRepository(AppDbContext dbContext) : IEventRepository
{
    public Task<PagedResponse<EventDto>> GetPublishedPagedAsync(EventQueryParameters parameters, CancellationToken cancellationToken)
    {
        var query = dbContext.Events.AsNoTracking()
            .Where(eventEntity => eventEntity.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(parameters.City))
        {
            var city = parameters.City.Trim().EscapeLike();
            query = query.Where(eventEntity => EF.Functions.ILike(eventEntity.Venue.City, city, "\\"));
        }
        if (parameters.CategoryId.HasValue)
        {
            query = query.Where(eventEntity => eventEntity.Categories.Any(category => category.Id == parameters.CategoryId.Value));
        }
        if (parameters.DateFrom.HasValue)
        {
            query = query.Where(eventEntity => eventEntity.StartDate >= parameters.DateFrom.Value);
        }
        if (parameters.DateTo.HasValue)
        {
            query = query.Where(eventEntity => eventEntity.StartDate <= parameters.DateTo.Value);
        }
        if (parameters.MaxPrice.HasValue)
        {
            query = query.Where(eventEntity => eventEntity.TicketTypes.Any(ticketType => ticketType.Price <= parameters.MaxPrice.Value));
        }
        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var pattern = $"%{parameters.Search.Trim().EscapeLike()}%";
            query = query.Where(eventEntity => EF.Functions.ILike(eventEntity.Title, pattern, "\\"));
        }

        var descending = string.Equals(parameters.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        var ordered = parameters.SortBy.ToLowerInvariant() switch
        {
            "price" => descending
                ? query.OrderByDescending(eventEntity => eventEntity.TicketTypes.Min(ticketType => (decimal?)ticketType.Price))
                : query.OrderBy(eventEntity => eventEntity.TicketTypes.Min(ticketType => (decimal?)ticketType.Price)),
            "title" => descending
                ? query.OrderByDescending(eventEntity => eventEntity.Title)
                : query.OrderBy(eventEntity => eventEntity.Title),
            _ => descending
                ? query.OrderByDescending(eventEntity => eventEntity.StartDate)
                : query.OrderBy(eventEntity => eventEntity.StartDate)
        };

        return ordered.ThenBy(eventEntity => eventEntity.Id)
            .Select(Projections.EventSummary)
            .ToPagedResponseAsync(parameters, cancellationToken);
    }

    public Task<PagedResponse<EventDto>> GetByOrganizerPagedAsync(
        int organizerId, bool publishedOnly, PageRequest pageRequest, CancellationToken cancellationToken) =>
        dbContext.Events.AsNoTracking()
            .Where(eventEntity => eventEntity.OrganizerId == organizerId)
            .Where(eventEntity => !publishedOnly || eventEntity.Status == EventStatus.Published)
            .OrderBy(eventEntity => eventEntity.StartDate).ThenBy(eventEntity => eventEntity.Id)
            .Select(Projections.EventSummary)
            .ToPagedResponseAsync(pageRequest, cancellationToken);

    public Task<EventDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Events.AsNoTracking()
            .Where(eventEntity => eventEntity.Id == id)
            .Select(Projections.EventDetails)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<EventDto?> GetSummaryAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Events.AsNoTracking()
            .Where(eventEntity => eventEntity.Id == id)
            .Select(Projections.EventSummary)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Event?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Events.FirstOrDefaultAsync(eventEntity => eventEntity.Id == id, cancellationToken);

    public Task<Event?> GetWithCategoriesAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Events.Include(eventEntity => eventEntity.Categories)
            .FirstOrDefaultAsync(eventEntity => eventEntity.Id == id, cancellationToken);

    public Task<Event?> GetWithTicketTypesAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Events.Include(eventEntity => eventEntity.TicketTypes)
            .FirstOrDefaultAsync(eventEntity => eventEntity.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Events.AnyAsync(eventEntity => eventEntity.Id == id, cancellationToken);

    public Task<bool> HasActiveOrdersAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Tickets.AnyAsync(ticket =>
            ticket.TicketType.EventId == id &&
            (ticket.Order.Status == OrderStatus.Pending || ticket.Order.Status == OrderStatus.Paid), cancellationToken);

    public void Add(Event eventEntity) => dbContext.Events.Add(eventEntity);
}
