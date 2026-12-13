using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface ITicketTypeRepository
{
    /// <summary>Tracked ticket types with their events (used when creating an order).</summary>
    Task<List<TicketType>> GetByIdsWithEventAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(int eventId, string name, CancellationToken cancellationToken);
    void Add(TicketType ticketType);
}
