using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("events")]
public class EventsController(IEventService eventService) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetEvents(
        [FromQuery] PageRequest pageRequest,
        [FromQuery] string? city,
        [FromQuery] int? categoryId,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? search,
        [FromQuery] string sortBy = "date",
        [FromQuery] string sortDir = "asc")
    {
        return Results.Ok(await eventService.GetEvents(city, categoryId, dateFrom, dateTo, maxPrice, search, sortBy, sortDir, pageRequest));
    }

    [HttpGet("{id:int}")]
    public async Task<IResult> GetEvent(int id)
    {
        return Results.Ok(await eventService.GetEvent(id));
    }

    [HttpPost]
    public async Task<IResult> AddEvent(EventCreateDto dto)
    {
        var eventDto = await eventService.AddEvent(dto);
        return Results.Created($"/events/{eventDto.Id}", eventDto);
    }

    [HttpPut("{id:int}")]
    public async Task<IResult> UpdateEvent(int id, EventUpdateDto dto)
    {
        await eventService.UpdateEvent(id, dto);
        return Results.NoContent();
    }

    [HttpPost("{id:int}/publish")]
    public async Task<IResult> PublishEvent(int id)
    {
        await eventService.PublishEvent(id);
        return Results.NoContent();
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IResult> CancelEvent(int id)
    {
        await eventService.CancelEvent(id);
        return Results.NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IResult> DeleteEvent(int id)
    {
        await eventService.DeleteEvent(id);
        return Results.NoContent();
    }

    [HttpPost("{id:int}/ticket-types")]
    public async Task<IResult> AddTicketType(int id, TicketTypeCreateDto dto)
    {
        var ticketType = await eventService.AddTicketType(id, dto);
        return Results.Json(ticketType, statusCode: StatusCodes.Status201Created);
    }

    [HttpGet("{id:int}/reviews")]
    public async Task<IResult> GetReviews(int id, [FromQuery] PageRequest pageRequest)
    {
        return Results.Ok(await eventService.GetReviews(id, pageRequest));
    }

    [HttpPost("{id:int}/reviews")]
    public async Task<IResult> AddReview(int id, ReviewCreateDto dto)
    {
        var review = await eventService.AddReview(id, dto);
        return Results.Json(review, statusCode: StatusCodes.Status201Created);
    }
}
