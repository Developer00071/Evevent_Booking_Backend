using Domain.Enums;

namespace Domain.Entities;

/// <summary>An account that can sign in. Attendees and organizers are linked to a user.</summary>
public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = null!;
    public string FullName { get; set; } = null!;

    /// <summary>Salted PBKDF2 hash (ASP.NET Core Identity format). The plain password is never stored.</summary>
    public string PasswordHash { get; set; } = null!;
    public UserRole Role { get; set; } = UserRole.Attendee;
    public bool EmailConfirmed { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public Attendee? Attendee { get; set; }
    public Organizer? Organizer { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<UserToken> Tokens { get; set; } = new List<UserToken>();
}
