namespace Application.DTOs;

/// <summary>Data for creating an order. Tickets are reserved for 15 minutes until the order is paid.</summary>
public class CreateOrderDto
{
    public int AttendeeId { get; set; }

    public List<CreateOrderItemDto> Items { get; set; } = [];
}
