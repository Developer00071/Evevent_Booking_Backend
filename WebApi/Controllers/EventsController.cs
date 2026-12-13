using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>Events: public catalog, lifecycle (draft → published → cancelled), ticket types and reviews.</summary>
[ApiController]
[Route("api/events")]
[Produces("application/json")]
public class EventsController(IEventService eventService) : ControllerBase
{
    /// <summary>Public catalog of published events with filters, sorting and paging (cached).</summary>
    [HttpGet]
    [ProducesResponseType<Response<PagedResponse<EventDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [AllowAnonymous]
    public async Task<ActionResult<Response<PagedResponse<EventDto>>>> GetEvents(
        [FromQuery] EventQueryParameters parameters, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<EventDto>>.Ok(await eventService.GetCatalogAsync(parameters, cancellationToken)));
    }

    /// <summary>Event details with venue, categories, ticket availability and rating (cached).</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<Response<EventDetailsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [AllowAnonymous]
    public async Task<ActionResult<Response<EventDetailsDto>>> GetEvent(int id, CancellationToken cancellationToken)
    {
        return Ok(Response<EventDetailsDto>.Ok(await eventService.GetDetailsAsync(id, cancellationToken)));
    }

    /// <summary>Creates a draft event.</summary>
    [HttpPost]
    [ProducesResponseType<Response<EventDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [Authorize(Roles = Roles.AdminOrOrganizer)]
    public async Task<ActionResult<Response<EventDto>>> CreateEvent(CreateEventDto dto, CancellationToken cancellationToken)
    {
        var eventDto = await eventService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetEvent), new { id = eventDto.Id }, Response<EventDto>.Ok(eventDto, "Event created as draft."));
    }

    /// <summary>Edits a draft event.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.AdminOrOrganizer)]
    public async Task<IActionResult> UpdateEvent(int id, UpdateEventDto dto, CancellationToken cancellationToken)
    {
        await eventService.UpdateAsync(id, dto, cancellationToken);
        return NoContent();
    }

    /// <summary>Publishes a draft event that has at least one ticket type.</summary>
    [HttpPost("{id:int}/publish")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.AdminOrOrganizer)]
    public async Task<IActionResult> PublishEvent(int id, CancellationToken cancellationToken)
    {
        await eventService.PublishAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Cancels the event and all its pending and paid orders.</summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.AdminOrOrganizer)]
    public async Task<IActionResult> CancelEvent(int id, CancellationToken cancellationToken)
    {
        await eventService.CancelAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Soft-deletes an event without active orders.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.AdminOrOrganizer)]
    public async Task<IActionResult> DeleteEvent(int id, CancellationToken cancellationToken)
    {
        await eventService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Adds a ticket type to the event.</summary>
    [HttpPost("{id:int}/ticket-types")]
    [ProducesResponseType<Response<TicketTypeDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.AdminOrOrganizer)]
    public async Task<ActionResult<Response<TicketTypeDto>>> AddTicketType(int id, CreateTicketTypeDto dto, CancellationToken cancellationToken)
    {
        var ticketType = await eventService.AddTicketTypeAsync(id, dto, cancellationToken);
        return CreatedAtAction(nameof(GetEvent), new { id }, Response<TicketTypeDto>.Ok(ticketType, "Ticket type added."));
    }

    /// <summary>Returns reviews of the event, newest first.</summary>
    [HttpGet("{id:int}/reviews")]
    [ProducesResponseType<Response<PagedResponse<ReviewDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [AllowAnonymous]
    public async Task<ActionResult<Response<PagedResponse<ReviewDto>>>> GetReviews(
        int id, [FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        return Ok(Response<PagedResponse<ReviewDto>>.Ok(await eventService.GetReviewsAsync(id, pageRequest, cancellationToken)));
    }

    /// <summary>Adds a review. Allowed after the event ended, for attendees with a checked-in ticket.</summary>
    [HttpPost("{id:int}/reviews")]
    [ProducesResponseType<Response<ReviewDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.Attendee)]
    public async Task<ActionResult<Response<ReviewDto>>> AddReview(int id, CreateReviewDto dto, CancellationToken cancellationToken)
    {
        var review = await eventService.AddReviewAsync(id, dto, cancellationToken);
        return Created($"/api/events/{id}/reviews", Response<ReviewDto>.Ok(review, "Review added."));
    }
}
