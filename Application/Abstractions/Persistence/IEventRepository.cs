using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IEventRepository
{
    /// <summary>Public catalog: published events with filters, sorting and paging.</summary>
    Task<PagedResponse<EventDto>> GetPublishedPagedAsync(EventQueryParameters parameters, CancellationToken cancellationToken);
    Task<PagedResponse<EventDto>> GetByOrganizerPagedAsync(int organizerId, bool publishedOnly, PageRequest pageRequest, CancellationToken cancellationToken);
    Task<EventDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken);
    Task<EventDto?> GetSummaryAsync(int id, CancellationToken cancellationToken);

    Task<Event?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<Event?> GetWithCategoriesAsync(int id, CancellationToken cancellationToken);
    Task<Event?> GetWithTicketTypesAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);

    /// <summary>True when the event has pending or paid orders.</summary>
    Task<bool> HasActiveOrdersAsync(int id, CancellationToken cancellationToken);
    void Add(Event eventEntity);
}
