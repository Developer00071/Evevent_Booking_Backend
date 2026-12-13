using Infrastructure.Data;

namespace WebApi.Extensions;

public static class WebApplicationExtensions
{
    /// <summary>Applies migrations and demo data according to the "Database" settings.</summary>
    public static Task InitializeDatabaseAsync(this WebApplication app)
    {
        var section = app.Configuration.GetSection("Database");
        return DatabaseInitializer.InitializeAsync(
            app.Services,
            migrate: section.GetValue<bool>("MigrateOnStartup"),
            seedDemoData: section.GetValue<bool>("SeedDemoData"));
    }
}
