using System.ComponentModel.DataAnnotations;

namespace Application.Options;

/// <summary>
/// SMTP settings bound from the "Smtp" configuration section.
/// Username and Password must come from User Secrets or environment variables.
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required(ErrorMessage = "Smtp:Host is not configured.")]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 587;

    public bool UseSsl { get; init; } = true;

    public string? Username { get; init; }

    public string? Password { get; init; }

    [Required(ErrorMessage = "Smtp:From is not configured.")]
    [EmailAddress]
    public string From { get; init; } = string.Empty;

    [Required]
    public string FromName { get; init; } = "Event Booking";
}
