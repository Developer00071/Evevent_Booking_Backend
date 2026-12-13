using System.Security.Claims;
using Application.Abstractions.Security;
using Application.Common;
using Infrastructure.Security;
using Microsoft.IdentityModel.JsonWebTokens;

namespace WebApi.Security;

/// <summary>Reads the signed-in user from the validated JWT of the current HTTP request.</summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
    public int? UserId => ReadInt(JwtRegisteredClaimNames.Sub);
    public string? Role => IsAuthenticated ? Principal!.FindFirstValue("role") : null;
    public int? AttendeeId => ReadInt(JwtTokenService.AttendeeIdClaim);
    public int? OrganizerId => ReadInt(JwtTokenService.OrganizerIdClaim);
    public bool IsAdmin => Role == Roles.Admin;

    private int? ReadInt(string claimType) =>
        IsAuthenticated && int.TryParse(Principal!.FindFirstValue(claimType), out var value) ? value : null;
}
