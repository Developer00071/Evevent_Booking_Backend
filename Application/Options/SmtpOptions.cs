using System.ComponentModel.DataAnnotations;

namespace Application.Options;

/// <summary>How outgoing emails are delivered.</summary>
public enum EmailDeliveryMethod
{
    /// <summary>Send through the SMTP server (Mailpit, Mailtrap, Gmail, SendGrid, ...).</summary>
    Smtp,

    /// <summary>Save every email as an .eml file into <see cref="SmtpOptions.PickupDirectory"/> (local development without SMTP).</summary>
    PickupDirectory
}

/// <summary>
/// Email settings bound from the "Smtp" configuration section.
/// Username and Password must come from User Secrets or environment variables.
/// </summary>
public sealed class SmtpOptions : IValidatableObject
{
    public const string SectionName = "Smtp";

    public EmailDeliveryMethod DeliveryMethod { get; init; } = EmailDeliveryMethod.Smtp;

    public string Host { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 587;

    /// <summary>true: TLS (STARTTLS on 587, implicit TLS on 465); false: plain connection (local catchers only).</summary>
    public bool UseSsl { get; init; } = true;

    public string? Username { get; init; }

    public string? Password { get; init; }

    [Required(ErrorMessage = "Smtp:From is not configured.")]
    [EmailAddress]
    public string From { get; init; } = string.Empty;

    [Required]
    public string FromName { get; init; } = "Event Booking";

    /// <summary>Folder for .eml files when DeliveryMethod is PickupDirectory.</summary>
    public string PickupDirectory { get; init; } = "emails";

    /// <summary>Delivery attempts per email before it is moved to the dead-letter list.</summary>
    [Range(1, 10)]
    public int MaxAttempts { get; init; } = 3;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DeliveryMethod == EmailDeliveryMethod.Smtp && string.IsNullOrWhiteSpace(Host))
        {
            yield return new ValidationResult("Smtp:Host is required when Smtp:DeliveryMethod is Smtp.", [nameof(Host)]);
        }
        if (DeliveryMethod == EmailDeliveryMethod.PickupDirectory && string.IsNullOrWhiteSpace(PickupDirectory))
        {
            yield return new ValidationResult("Smtp:PickupDirectory is required when Smtp:DeliveryMethod is PickupDirectory.", [nameof(PickupDirectory)]);
        }
    }
}
