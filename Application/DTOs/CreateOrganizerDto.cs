namespace Application.DTOs;

/// <summary>Data for registering an event organizer.</summary>
public class CreateOrganizerDto
{
    /// <example>Skyline Events</example>
    public string CompanyName { get; set; } = string.Empty;

    /// <example>contact@skyline-events.example</example>
    public string ContactEmail { get; set; } = string.Empty;

    /// <example>+1 212 555 0100</example>
    public string? Phone { get; set; }
}
