using System.ComponentModel.DataAnnotations;

namespace Application.Options;

/// <summary>Account security settings bound from the "Auth" configuration section.</summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>Base URL of the frontend; links in emails point to it.</summary>
    [Required, Url]
    public string FrontendBaseUrl { get; init; } = "http://localhost:5173";

    public bool RequireConfirmedEmail { get; init; } = true;

    [Range(1, 168)]
    public int EmailConfirmationTokenHours { get; init; } = 24;

    [Range(5, 1440)]
    public int PasswordResetTokenMinutes { get; init; } = 60;

    [Range(1, 50)]
    public int MaxFailedLoginAttempts { get; init; } = 5;

    [Range(1, 1440)]
    public int LockoutMinutes { get; init; } = 15;
}
