using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>People who buy tickets.</summary>
[ApiController]
[Route("api/attendees")]
[Produces("application/json")]
public class AttendeesController(IAttendeeService attendeeService) : ControllerBase
{
    /// <summary>Returns attendees.</summary>
    [HttpGet]
    [ProducesResponseType<Response<PagedResponse<AttendeeDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<Response<PagedResponse<AttendeeDto>>>> GetAttendees(
        [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<AttendeeDto>>.Ok(await attendeeService.GetPagedAsync(pageRequest, cancellationToken)));
    }

    /// <summary>Creates an attendee record without an account (admin tool). People sign up via /api/auth/register.</summary>
    [HttpPost]
    [ProducesResponseType<Response<AttendeeDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<Response<AttendeeDto>>> CreateAttendee(CreateAttendeeDto dto, CancellationToken cancellationToken)
    {
        var attendee = await attendeeService.CreateAsync(dto, cancellationToken);
        return Created($"/api/attendees/{attendee.Id}", Response<AttendeeDto>.Ok(attendee, "Attendee registered."));
    }

    /// <summary>Returns the attendee profile (own profile, or any for admins).</summary>
    [HttpGet("{id:int}/profile")]
    [ProducesResponseType<Response<AttendeeProfileDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Response<AttendeeProfileDto>>> GetProfile(int id, CancellationToken cancellationToken)
    {
        return Ok(Response<AttendeeProfileDto>.Ok(await attendeeService.GetProfileAsync(id, cancellationToken)));
    }

    /// <summary>Creates or replaces the attendee profile (own profile, or any for admins).</summary>
    [HttpPut("{id:int}/profile")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile(int id, UpdateAttendeeProfileDto dto, CancellationToken cancellationToken)
    {
        await attendeeService.UpdateProfileAsync(id, dto, cancellationToken);
        return NoContent();
    }

    /// <summary>Returns the attendee's orders, newest first (own data, or any for admins).</summary>
    [HttpGet("{id:int}/orders")]
    [ProducesResponseType<Response<PagedResponse<OrderDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Response<PagedResponse<OrderDto>>>> GetOrders(
        int id, [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<OrderDto>>.Ok(await attendeeService.GetOrdersAsync(id, pageRequest, cancellationToken)));
    }

    /// <summary>Returns the attendee's tickets, newest first (own data, or any for admins).</summary>
    [HttpGet("{id:int}/tickets")]
    [ProducesResponseType<Response<PagedResponse<TicketDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Response<PagedResponse<TicketDto>>>> GetTickets(
        int id, [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<TicketDto>>.Ok(await attendeeService.GetTicketsAsync(id, pageRequest, cancellationToken)));
    }
}
