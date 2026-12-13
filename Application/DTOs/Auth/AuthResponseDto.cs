namespace Application.DTOs.Auth;

/// <summary>
/// Result of login and refresh. The refresh token is not in the body: it is set as an HttpOnly cookie,
/// so JavaScript (and an XSS attack) cannot read it.
/// </summary>
public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    public CurrentUserDto User { get; set; } = new();
}

/// <summary>Internal result of the auth service: the response body plus the refresh token for the cookie.</summary>
public sealed record AuthResult(AuthResponseDto Response, string RefreshToken, DateTime RefreshTokenExpiresAt);
