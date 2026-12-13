using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("venues")]
public class VenuesController(IVenueService venueService) : ControllerBase
{
    [HttpPost]
    public async Task<IResult> AddVenue(VenueCreateDto dto)
    {
        var venue = await venueService.AddVenue(dto);
        return Results.Created("/venues", venue);
    }

    [HttpGet]
    public async Task<IResult> GetVenues([FromQuery] PageRequest pageRequest)
    {
        return Results.Ok(await venueService.GetVenues(pageRequest));
    }

    [HttpDelete("{id:int}")]
    public async Task<IResult> DeleteVenue(int id)
    {
        await venueService.DeleteVenue(id);
        return Results.NoContent();
    }
}
