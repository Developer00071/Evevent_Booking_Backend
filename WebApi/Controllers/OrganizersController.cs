using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>Companies that organize events.</summary>
[ApiController]
[Route("api/organizers")]
[Produces("application/json")]
public class OrganizersController(IOrganizerService organizerService) : ControllerBase
{
    /// <summary>Returns organizers ordered by company name.</summary>
    [HttpGet]
    [ProducesResponseType<Response<PagedResponse<OrganizerDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [AllowAnonymous]
    public async Task<ActionResult<Response<PagedResponse<OrganizerDto>>>> GetOrganizers(
        [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<OrganizerDto>>.Ok(await organizerService.GetPagedAsync(pageRequest, cancellationToken)));
    }

    /// <summary>Creates an organizer company without an account (admin tool). Organizers sign up via /api/auth/register-organizer.</summary>
    [HttpPost]
    [ProducesResponseType<Response<OrganizerDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<Response<OrganizerDto>>> CreateOrganizer(CreateOrganizerDto dto, CancellationToken cancellationToken)
    {
        var organizer = await organizerService.CreateAsync(dto, cancellationToken);
        return Created($"/api/organizers/{organizer.Id}", Response<OrganizerDto>.Ok(organizer, "Organizer created."));
    }

    /// <summary>Events of the organizer. Others see only published events; the organizer and admins see all.</summary>
    [HttpGet("{id:int}/events")]
    [ProducesResponseType<Response<PagedResponse<EventDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [AllowAnonymous]
    public async Task<ActionResult<Response<PagedResponse<EventDto>>>> GetOrganizerEvents(
        int id, [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<EventDto>>.Ok(await organizerService.GetEventsAsync(id, pageRequest, cancellationToken)));
    }
}
