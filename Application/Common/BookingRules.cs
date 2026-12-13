namespace Application.Common;

/// <summary>Business rules of the booking process in one place.</summary>
public static class BookingRules
{
    /// <summary>How long tickets of an unpaid order stay reserved.</summary>
    public static readonly TimeSpan ReservationTime = TimeSpan.FromMinutes(15);

    /// <summary>Maximum number of active tickets one attendee can hold for one event.</summary>
    public const int MaxTicketsPerAttendeePerEvent = 5;

    /// <summary>Check-in opens this long before the event starts.</summary>
    public static readonly TimeSpan CheckInOpensBefore = TimeSpan.FromHours(2);
}
