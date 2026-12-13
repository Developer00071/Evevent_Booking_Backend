using Application.Abstractions.Security;
using Application.Common;

namespace Application.UnitTests.Fakes;

public sealed class FakeCurrentUser : ICurrentUser
{
    public int? UserId { get; init; }
    public string? Role { get; init; }
    public int? AttendeeId { get; init; }
    public int? OrganizerId { get; init; }
    public bool IsAuthenticated => UserId.HasValue;
    public bool IsAdmin => Role == Roles.Admin;

    public static FakeCurrentUser Anonymous => new();
    public static FakeCurrentUser Attendee(int attendeeId, int userId = 100) => new() { UserId = userId, Role = Roles.Attendee, AttendeeId = attendeeId };
    public static FakeCurrentUser Organizer(int organizerId, int userId = 200) => new() { UserId = userId, Role = Roles.Organizer, OrganizerId = organizerId };
    public static FakeCurrentUser Admin(int userId = 1) => new() { UserId = userId, Role = Roles.Admin };
}
