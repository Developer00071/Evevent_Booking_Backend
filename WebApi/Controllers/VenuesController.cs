using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>Venues where events take place.</summary>
[ApiController]
[Route("api/venues")]
[Produces("application/json")]
public class VenuesController(IVenueService venueService) : ControllerBase
{
    /// <summary>Returns venues ordered by name.</summary>
    [HttpGet]
    [ProducesResponseType<Response<PagedResponse<VenueDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [AllowAnonymous]
    public async Task<ActionResult<Response<PagedResponse<VenueDto>>>> GetVenues(
        [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<VenueDto>>.Ok(await venueService.GetPagedAsync(pageRequest, cancellationToken)));
    }

    /// <summary>Creates a venue.</summary>
    [HttpPost]
    [ProducesResponseType<Response<VenueDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<Response<VenueDto>>> CreateVenue(CreateVenueDto dto, CancellationToken cancellationToken)
    {
        var venue = await venueService.CreateAsync(dto, cancellationToken);
        return Created($"/api/venues/{venue.Id}", Response<VenueDto>.Ok(venue, "Venue created."));
    }

    /// <summary>Deletes a venue that has no events.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> DeleteVenue(int id, CancellationToken cancellationToken)
    {
        await venueService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
