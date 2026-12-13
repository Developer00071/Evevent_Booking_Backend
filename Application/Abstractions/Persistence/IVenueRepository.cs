using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IVenueRepository
{
    Task<PagedResponse<VenueDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken);
    Task<Venue?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);

    /// <summary>True when the venue is used by any event, including soft-deleted ones.</summary>
    Task<bool> HasEventsAsync(int id, CancellationToken cancellationToken);
    void Add(Venue venue);
    void Remove(Venue venue);
}
