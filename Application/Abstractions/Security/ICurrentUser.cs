namespace Application.Abstractions.Security;

/// <summary>The user of the current request, read from the JWT claims.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    int? UserId { get; }
    string? Role { get; }
    int? AttendeeId { get; }
    int? OrganizerId { get; }
    bool IsAdmin { get; }
}
