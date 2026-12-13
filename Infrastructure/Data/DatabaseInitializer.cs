using Application.Abstractions.Security;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Data;

/// <summary>
/// Applies pending migrations and seeds data on startup.
/// Controlled by "Database:MigrateOnStartup", "Database:SeedDemoData" and, for production,
/// "Seed:AdminEmail" + "Seed:AdminPassword" (environment variables) to create the first admin.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services, bool migrate, bool seedDemoData, CancellationToken cancellationToken = default)
    {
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

        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        if (seedDemoData)
        {
            await DemoDataSeeder.SeedAsync(dbContext, logger, cancellationToken);
            await DemoUserSeeder.SeedAsync(dbContext, passwordHasher, logger, cancellationToken);
        }

        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        await EnsureAdminAsync(dbContext, passwordHasher, configuration, logger, cancellationToken);
    }

    /// <summary>Creates the first admin from configuration if it does not exist yet. The password is never logged.</summary>
    private static async Task EnsureAdminAsync(
        AppDbContext dbContext, IPasswordHasher passwordHasher, IConfiguration configuration, ILogger logger, CancellationToken cancellationToken)
    {
        var email = configuration["Seed:AdminEmail"]?.Trim().ToLowerInvariant();
        var password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }
        if (await dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return;
        }

        dbContext.Users.Add(new User
        {
            Email = email,
            FullName = "Administrator",
            PasswordHash = passwordHasher.Hash(password),
            Role = UserRole.Admin,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Admin account {Email} created from configuration.", email);
    }
}
