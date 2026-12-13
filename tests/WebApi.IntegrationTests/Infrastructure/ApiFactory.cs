using Application.Abstractions.Email;
using Infrastructure.Email;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using WebApi.BackgroundServices;

namespace WebApi.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real API in memory against a fresh PostgreSQL database (migrations + demo seed applied on startup).
/// Background jobs are disabled and emails are captured instead of sent.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string? serverConnectionString = TestDatabase.ResolveServerConnectionString();
    private readonly string databaseName = $"eventbooking_tests_{Guid.NewGuid():N}";

    public CapturingEmailService Emails { get; } = new();

    /// <summary>Why the integration tests are skipped, or null when PostgreSQL is reachable.</summary>
    public string? UnavailableReason { get; private set; }

    public bool IsAvailable => UnavailableReason is null;

    private string DatabaseConnectionString =>
        new NpgsqlConnectionStringBuilder(serverConnectionString) { Database = databaseName }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", DatabaseConnectionString);
        builder.UseSetting("ConnectionStrings:Redis", string.Empty);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Database:SeedDemoData", "true");
        builder.UseSetting("Jwt:Key", "integration-tests-only-signing-key-0123456789");
        builder.UseSetting("Smtp:DeliveryMethod", "PickupDirectory");
        builder.UseSetting("Smtp:From", "tests@eventbooking.local");
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:5173");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "10000");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
        builder.UseSetting("Serilog:MinimumLevel:Override:Microsoft.EntityFrameworkCore", "Fatal");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailService>();
            services.AddSingleton<IEmailService>(Emails);

            var backgroundJobs = services
                .Where(descriptor => descriptor.ServiceType == typeof(IHostedService) &&
                    (descriptor.ImplementationType == typeof(EmailDispatcher) || descriptor.ImplementationType == typeof(OrderExpirationService)))
                .ToList();
            foreach (var descriptor in backgroundJobs)
            {
                services.Remove(descriptor);
            }
        });
    }

    public async ValueTask InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(serverConnectionString))
        {
            UnavailableReason = $"No PostgreSQL configured. Set {TestDatabase.EnvironmentVariable} or ConnectionStrings:DefaultConnection in the WebApi User Secrets.";
            return;
        }

        try
        {
            await using var connection = new NpgsqlConnection(AdminConnectionString);
            await connection.OpenAsync();
        }
        catch (Exception exception)
        {
            UnavailableReason = $"PostgreSQL is not reachable ({exception.GetType().Name}: {exception.Message}).";
            return;
        }

        _ = Server; // starts the app: applies migrations and seeds demo data
    }

    private string AdminConnectionString =>
        new NpgsqlConnectionStringBuilder(serverConnectionString) { Database = "postgres", Pooling = false }.ConnectionString;

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (!IsAvailable)
        {
            return;
        }

        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(AdminConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Client with https base address (the refresh cookie is Secure) and manual cookie handling.</summary>
    public HttpClient CreateApiClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false,
        AllowAutoRedirect = false
    });
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
