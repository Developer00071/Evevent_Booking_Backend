using Application.DTOs;

namespace Application.Interfaces;

public interface IVenueService
{
    Task<VenueDto> AddVenue(VenueCreateDto dto);
    Task<List<VenueDto>> GetVenues();
    Task DeleteVenue(int id);
}
