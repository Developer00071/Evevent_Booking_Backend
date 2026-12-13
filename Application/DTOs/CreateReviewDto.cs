namespace Application.DTOs;

/// <summary>Review of a finished event by the signed-in attendee who checked in.</summary>
public class CreateReviewDto
{
    /// <summary>Rating from 1 to 5.</summary>
    /// <example>5</example>
    public int Rating { get; set; }

    public string? Comment { get; set; }
}
