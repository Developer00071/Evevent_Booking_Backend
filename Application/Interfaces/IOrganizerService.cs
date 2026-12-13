using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IOrganizerService
{
    Task<OrganizerDto> CreateAsync(CreateOrganizerDto dto, CancellationToken cancellationToken = default);
    Task<PagedResponse<OrganizerDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken = default);
    Task<PagedResponse<EventDto>> GetEventsAsync(int organizerId, PageRequest pageRequest, CancellationToken cancellationToken = default);
}
