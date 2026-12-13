namespace Application.DTOs;

/// <summary>Data for creating an event. New events start as Draft.</summary>
public class CreateEventDto
{
    /// <example>Summer Jazz Night</example>
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Start date and time in UTC.</summary>
    public DateTime StartDate { get; set; }

    /// <summary>End date and time in UTC. Must be later than StartDate.</summary>
    public DateTime EndDate { get; set; }

    public int VenueId { get; set; }

    /// <summary>Required for admins. Organizers always create events for their own company, so the value is ignored.</summary>
    public int? OrganizerId { get; set; }

    public List<int> CategoryIds { get; set; } = [];
}
