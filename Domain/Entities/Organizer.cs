namespace Domain.Entities;

public class Organizer
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = null!;
    public string ContactEmail { get; set; } = null!;
    public string? Phone { get; set; }

    /// <summary>Account that owns this profile (null for records created without an account).</summary>
    public int? UserId { get; set; }
    public User? User { get; set; }

    public ICollection<Event> Events { get; set; } = new List<Event>();
}
