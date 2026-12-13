namespace WebApi.Security;

public static class RateLimitPolicies
{
    /// <summary>Brute-force protection for login, registration and password endpoints: per client IP.</summary>
    public const string Auth = "auth";
}
