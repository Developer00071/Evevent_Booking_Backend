namespace Domain.Entities;

public class TicketType
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string Name { get; set; } = null!;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public int SoldCount { get; set; }

    /// <summary>Concurrency token (mapped to PostgreSQL xmin).</summary>
    public uint Version { get; set; }

    public Event Event { get; set; } = null!;
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}
