using Application.Abstractions.Security;
using Application.Exceptions;

namespace Application.Common;

/// <summary>Resource ownership rules shared by the services.</summary>
public static class CurrentUserExtensions
{
    /// <summary>Admins manage every event; organizers manage only events of their own company.</summary>
    public static bool CanManageEvent(this ICurrentUser user, int organizerId) =>
        user.IsAdmin || (user.OrganizerId.HasValue && user.OrganizerId.Value == organizerId);

    public static void EnsureCanManageEvent(this ICurrentUser user, int organizerId)
    {
        if (!user.CanManageEvent(organizerId))
        {
            throw new ForbiddenException("You can manage only events of your own organization.");
        }
    }

    /// <summary>An attendee can access only their own data; admins can access everything.</summary>
    public static void EnsureIsAttendeeOrAdmin(this ICurrentUser user, int attendeeId)
    {
        if (!user.IsAdmin && user.AttendeeId != attendeeId)
        {
            throw new ForbiddenException();
        }
    }

    /// <summary>Attendee profile id of the signed-in user, or 403 when the user is not an attendee.</summary>
    public static int RequireAttendeeId(this ICurrentUser user) =>
        user.AttendeeId ?? throw new ForbiddenException("Only attendee accounts can do this.");
}
