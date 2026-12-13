namespace Application.DTOs;

/// <summary>Optional profile details of an attendee.</summary>
public class UpdateAttendeeProfileDto
{
    public DateTime? DateOfBirth { get; set; }

    /// <example>San Francisco</example>
    public string? City { get; set; }

    public string? Bio { get; set; }
}
