namespace Application.DTOs;

/// <summary>Data for registering a new attendee.</summary>
public class CreateAttendeeDto
{
    /// <example>Alice Johnson</example>
    public string FullName { get; set; } = string.Empty;

    /// <example>alice@example.com</example>
    public string Email { get; set; } = string.Empty;
}
