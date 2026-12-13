using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("attendees")]
public class AttendeesController(IAttendeeService attendeeService) : ControllerBase
{
    [HttpPost]
    public async Task<IResult> AddAttendee(AttendeeCreateDto dto)
    {
        var attendee = await attendeeService.AddAttendee(dto);
        return Results.Created("/attendees", attendee);
    }

    [HttpGet]
    public async Task<IResult> GetAttendees([FromQuery] PageRequest pageRequest)
    {
        return Results.Ok(await attendeeService.GetAttendees(pageRequest));
    }

    [HttpPut("{id:int}/profile")]
    public async Task<IResult> UpdateProfile(int id, AttendeeProfileDto dto)
    {
        await attendeeService.UpdateAttendeeProfile(id, dto);
        return Results.NoContent();
    }

    [HttpGet("{id:int}/orders")]
    public async Task<IResult> GetOrders(int id, [FromQuery] PageRequest pageRequest)
    {
        return Results.Ok(await attendeeService.GetAttendeeOrders(id, pageRequest));
    }

    [HttpGet("{id:int}/tickets")]
    public async Task<IResult> GetTickets(int id, [FromQuery] PageRequest pageRequest)
    {
        return Results.Ok(await attendeeService.GetAttendeeTickets(id, pageRequest));
    }
}
