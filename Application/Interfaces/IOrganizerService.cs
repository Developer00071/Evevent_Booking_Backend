using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IOrganizerService
{
    Task<OrganizerDto> AddOrganizer(OrganizerCreateDto dto);
    Task<PagedResponse<OrganizerDto>> GetOrganizers(PageRequest pageRequest);
    Task<PagedResponse<EventDto>> GetOrganizerEvents(int id, PageRequest pageRequest);
}
