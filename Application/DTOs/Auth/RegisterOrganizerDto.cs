namespace Application.DTOs.Auth;

/// <summary>Registration of an organizer account together with the company profile.</summary>
public class RegisterOrganizerDto : RegisterDto
{
    /// <example>Skyline Events</example>
    public string CompanyName { get; set; } = string.Empty;

    /// <example>+1 212 555 0100</example>
    public string? Phone { get; set; }
}
