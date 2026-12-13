using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>Sales analytics.</summary>
[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public class ReportsController(IReportService reportService) : ControllerBase
{
    /// <summary>Sales, revenue, occupancy and check-in rate per ticket type of the event.</summary>
    [HttpGet("events/{id:int}/sales")]
    [ProducesResponseType<Response<List<TicketTypeSalesDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [Authorize(Roles = Roles.AdminOrOrganizer)]
    public async Task<ActionResult<Response<List<TicketTypeSalesDto>>>> GetEventSales(int id, CancellationToken cancellationToken)
    {
        return Ok(Response<List<TicketTypeSalesDto>>.Ok(await reportService.GetEventSalesAsync(id, cancellationToken)));
    }

    /// <summary>Events with the highest revenue from paid tickets.</summary>
    /// <param name="count">How many events to return (1–100).</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    [HttpGet("top-events")]
    [ProducesResponseType<Response<List<TopEventDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<Response<List<TopEventDto>>>> GetTopEvents([FromQuery] int count = 5, CancellationToken cancellationToken = default)
    {
        return Ok(Response<List<TopEventDto>>.Ok(await reportService.GetTopEventsAsync(count, cancellationToken)));
    }
}
