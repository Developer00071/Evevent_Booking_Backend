namespace Application.DTOs;

/// <summary>Attendee profile details (all fields optional).</summary>
public class AttendeeProfileDto
{
    public int AttendeeId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? City { get; set; }
    public string? Bio { get; set; }
}
