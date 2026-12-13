namespace Application.DTOs;

/// <summary>Data for creating an order for the signed-in attendee. Tickets are reserved for 15 minutes until the order is paid.</summary>
public class CreateOrderDto
{
    public List<CreateOrderItemDto> Items { get; set; } = [];
}
