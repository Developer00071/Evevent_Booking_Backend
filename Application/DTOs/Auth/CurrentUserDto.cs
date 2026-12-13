namespace Application.DTOs.Auth;

/// <summary>The signed-in user.</summary>
public class CurrentUserDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    /// <summary>Admin, Organizer or Attendee.</summary>
    public string Role { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public int? AttendeeId { get; set; }
    public int? OrganizerId { get; set; }
}
