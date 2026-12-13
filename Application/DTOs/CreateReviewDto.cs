namespace Application.DTOs;

/// <summary>Review of a finished event by an attendee who checked in.</summary>
public class CreateReviewDto
{
    public int AttendeeId { get; set; }

    /// <summary>Rating from 1 to 5.</summary>
    /// <example>5</example>
    public int Rating { get; set; }

    public string? Comment { get; set; }
}
