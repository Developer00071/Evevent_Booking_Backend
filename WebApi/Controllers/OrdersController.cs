using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>Orders: tickets are reserved for 15 minutes until the order is paid.</summary>
[ApiController]
[Route("api/orders")]
[Produces("application/json")]
public class OrdersController(IOrderService orderService) : ControllerBase
{
    /// <summary>Creates a pending order for the signed-in attendee and reserves the tickets.</summary>
    [HttpPost]
    [ProducesResponseType<Response<OrderDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.Attendee)]
    public async Task<ActionResult<Response<OrderDto>>> CreateOrder(CreateOrderDto dto, CancellationToken cancellationToken)
    {
        var order = await orderService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, Response<OrderDto>.Ok(order, "Order created. Pay within 15 minutes."));
    }

    /// <summary>Returns an order with its tickets (own orders, or any for admins).</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<Response<OrderDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Response<OrderDto>>> GetOrder(int id, CancellationToken cancellationToken)
    {
        return Ok(Response<OrderDto>.Ok(await orderService.GetAsync(id, cancellationToken)));
    }

    /// <summary>Marks a pending, not expired order as paid (payment is simulated).</summary>
    [HttpPost("{id:int}/pay")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [Authorize(Roles = Roles.Attendee)]
    public async Task<IActionResult> PayOrder(int id, CancellationToken cancellationToken)
    {
        await orderService.PayAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Cancels a pending order and releases its tickets (own orders, or any for admins).</summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken cancellationToken)
    {
        await orderService.CancelAsync(id, cancellationToken);
        return NoContent();
    }
}
