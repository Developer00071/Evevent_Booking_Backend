using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IOrderRepository
{
    Task<OrderDto?> GetDtoAsync(int id, CancellationToken cancellationToken);
    Task<PagedResponse<OrderDto>> GetByAttendeePagedAsync(int attendeeId, PageRequest pageRequest, CancellationToken cancellationToken);
    Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Tracked order with tickets and their ticket types.</summary>
    Task<Order?> GetWithTicketsAsync(int id, CancellationToken cancellationToken);

    /// <summary>Tracked pending orders created before <paramref name="createdBefore"/>, with tickets and ticket types.</summary>
    Task<List<Order>> GetPendingCreatedBeforeAsync(DateTime createdBefore, CancellationToken cancellationToken);

    /// <summary>Tracked pending and paid orders that contain tickets for the event, with attendees, tickets and ticket types.</summary>
    Task<List<Order>> GetActiveForEventAsync(int eventId, CancellationToken cancellationToken);
    void Add(Order order);
}
