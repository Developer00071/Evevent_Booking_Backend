namespace Application.Common;

/// <summary>Role names used in JWT claims and [Authorize(Roles = ...)]. Match <see cref="Domain.Enums.UserRole"/>.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Organizer = "Organizer";
    public const string Attendee = "Attendee";

    public const string AdminOrOrganizer = Admin + "," + Organizer;
}
