using System.ComponentModel.DataAnnotations;

namespace WebApi.Options;

/// <summary>
/// CORS settings bound from the "Cors" configuration section.
/// Only the listed frontend origins are allowed to call the API from a browser.
/// </summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "Frontend";

    [Required]
    [MinLength(1, ErrorMessage = "Cors:AllowedOrigins must contain at least one origin.")]
    public string[] AllowedOrigins { get; init; } = [];
}
