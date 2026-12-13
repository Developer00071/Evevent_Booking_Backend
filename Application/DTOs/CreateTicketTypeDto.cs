namespace Application.DTOs;

/// <summary>Data for adding a ticket type to an event.</summary>
public class CreateTicketTypeDto
{
    /// <example>Standard</example>
    public string Name { get; set; } = string.Empty;

    /// <example>45.00</example>
    public decimal Price { get; set; }

    /// <example>200</example>
    public int Quantity { get; set; }
}
