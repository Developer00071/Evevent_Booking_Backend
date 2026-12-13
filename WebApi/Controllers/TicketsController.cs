using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>Tickets and check-in at the entrance.</summary>
[ApiController]
[Route("api/tickets")]
[Produces("application/json")]
public class TicketsController(ITicketService ticketService) : ControllerBase
{
    /// <summary>Returns a ticket by its unique code (QR value). Visible to the owner, the event organizer and admins.</summary>
    [HttpGet("{code:guid}")]
    [ProducesResponseType<Response<TicketDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Response<TicketDto>>> GetTicket(Guid code, CancellationToken cancellationToken)
    {
        return Ok(Response<TicketDto>.Ok(await ticketService.GetAsync(code, cancellationToken)));
    }

    /// <summary>Checks in a paid ticket at the entrance (event organizer or admin). Opens two hours before the event.</summary>
    [HttpPost("{code:guid}/check-in")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.AdminOrOrganizer)]
    public async Task<IActionResult> CheckIn(Guid code, CancellationToken cancellationToken)
    {
        await ticketService.CheckInAsync(code, cancellationToken);
        return NoContent();
    }
}
