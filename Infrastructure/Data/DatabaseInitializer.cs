using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Data;

/// <summary>
/// Applies pending migrations and seeds demo data on startup.
/// Controlled by the "Database:MigrateOnStartup" and "Database:SeedDemoData" settings.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services, bool migrate, bool seedDemoData, CancellationToken cancellationToken = default)
    {
        if (!migrate && !seedDemoData)
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        if (migrate)
        {
            var pending = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            if (pending.Count > 0)
            {
                logger.LogInformation("Applying {Count} pending migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
                await dbContext.Database.MigrateAsync(cancellationToken);
            }
        }

        if (seedDemoData)
        {
            await DemoDataSeeder.SeedAsync(dbContext, logger, cancellationToken);
        }
    }
}
