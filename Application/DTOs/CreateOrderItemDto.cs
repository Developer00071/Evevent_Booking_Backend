namespace Application.DTOs;

/// <summary>One line of an order.</summary>
public class CreateOrderItemDto
{
    public int TicketTypeId { get; set; }

    /// <example>2</example>
    public int Quantity { get; set; }
}
