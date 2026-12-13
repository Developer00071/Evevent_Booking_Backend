namespace Application.DTOs;

/// <summary>Data for creating a venue.</summary>
public class CreateVenueDto
{
    /// <example>Main Hall</example>
    public string Name { get; set; } = string.Empty;

    /// <example>1 Main Street</example>
    public string Address { get; set; } = string.Empty;

    /// <example>New York</example>
    public string City { get; set; } = string.Empty;

    /// <example>500</example>
    public int Capacity { get; set; }
}
