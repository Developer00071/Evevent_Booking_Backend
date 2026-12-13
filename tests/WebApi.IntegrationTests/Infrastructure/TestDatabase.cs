using Microsoft.Extensions.Configuration;

namespace WebApi.IntegrationTests.Infrastructure;

/// <summary>
/// Where the integration tests get a PostgreSQL server from:
/// 1) the EVENTBOOKING_TEST_DB environment variable (CI), or
/// 2) the developer's WebApi User Secrets (ConnectionStrings:DefaultConnection).
/// A separate, uniquely named database is created for every test run and dropped afterwards.
/// </summary>
public static class TestDatabase
{
    public const string EnvironmentVariable = "EVENTBOOKING_TEST_DB";
    private const string WebApiUserSecretsId = "event-booking-platform-webapi";

    public static string? ResolveServerConnectionString()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        var secrets = new ConfigurationBuilder().AddUserSecrets(WebApiUserSecretsId).Build();
        return secrets.GetConnectionString("DefaultConnection");
    }
}
