using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IVenueService
{
    Task<VenueDto> CreateAsync(CreateVenueDto dto, CancellationToken cancellationToken = default);
    Task<PagedResponse<VenueDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
