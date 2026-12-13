namespace WebApi.Security;

/// <summary>
/// The refresh token travels only in an HttpOnly, Secure, SameSite=Strict cookie limited to /api/auth,
/// so JavaScript cannot read it and it is not sent to any other endpoint.
/// </summary>
public static class RefreshTokenCookie
{
    public const string Name = "refresh_token";
    private const string Path = "/api/auth";

    public static void Set(HttpResponse response, string token, DateTime expiresAt) =>
        response.Cookies.Append(Name, token, CreateOptions(expiresAt));

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, CreateOptions(null));

    private static CookieOptions CreateOptions(DateTime? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true, // browsers accept Secure cookies on http://localhost during development
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expiresAt,
        IsEssential = true
    };
}
