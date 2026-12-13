using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IVenueService
{
    Task<VenueDto> AddVenue(VenueCreateDto dto);
    Task<PagedResponse<VenueDto>> GetVenues(PageRequest pageRequest);
    Task DeleteVenue(int id);
}
