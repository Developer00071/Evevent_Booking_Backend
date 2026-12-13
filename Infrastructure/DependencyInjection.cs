using Application.Abstractions.Caching;
using Application.Abstractions.Email;
using Application.Abstractions.Locking;
using Application.Abstractions.Media;
using Application.Abstractions.Security;
using Application.Options;
using Application.Abstractions.Persistence;
using Infrastructure.Caching;
using Infrastructure.Data;
using Infrastructure.Email;
using Infrastructure.HealthChecks;
using Infrastructure.Locking;
using Infrastructure.Media;
using Infrastructure.Repositories;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers EF Core (PostgreSQL), repositories, unit of work, security services, emails, HybridCache and health checks.
    /// When "ConnectionStrings:Redis" is set, Redis is used as the L2 cache, the email queue and the lock store;
    /// otherwise everything falls back to in-process implementations.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. Set it via User Secrets or ConnectionStrings__DefaultConnection.");
        }

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql
            .EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(2), errorCodesToAdd: null)
            .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<IOrganizerRepository, OrganizerRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<ITicketTypeRepository, TicketTypeRepository>();
        services.AddScoped<IAttendeeRepository, AttendeeRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IUserRepository, UserRepository>();

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IQrCodeGenerator, QrCodeGenerator>();

        // Emails: rendered and queued by the request, delivered by a background worker.
        services.AddSingleton<EmailTemplateRenderer>();
        services.AddSingleton<IEmailService, QueuedEmailService>();
        services.AddSingleton<IEmailSender>(provider =>
            provider.GetRequiredService<SmtpOptions>().DeliveryMethod == EmailDeliveryMethod.PickupDirectory
                ? ActivatorUtilities.CreateInstance<PickupDirectoryEmailSender>(provider)
                : ActivatorUtilities.CreateInstance<SmtpEmailSender>(provider));
        services.AddHostedService<EmailDispatcher>();

        var healthChecks = services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("postgresql", HealthStatus.Unhealthy);

        services.AddHybridCache(options =>
        {
            options.MaximumPayloadBytes = 1024 * 1024;
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromMinutes(5)
            };
        });
        services.AddSingleton<ICacheService, HybridCacheService>();

        var redisConnectionString = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnectionString))
        {
            // AbortOnConnectFail=false: the API starts even if Redis is temporarily down and reconnects later.
            var redisOptions = ConfigurationOptions.Parse(redisConnectionString);
            redisOptions.AbortOnConnectFail = false;
            var multiplexer = ConnectionMultiplexer.Connect(redisOptions);
            services.AddSingleton<IConnectionMultiplexer>(multiplexer);
            services.AddStackExchangeRedisCache(options =>
            {
                options.ConnectionMultiplexerFactory = () => Task.FromResult<IConnectionMultiplexer>(multiplexer);
                options.InstanceName = "eventbooking:";
            });

            // Without Redis the API still works (memory cache only), so the check reports Degraded, not Unhealthy.
            healthChecks.AddCheck<RedisHealthCheck>("redis", HealthStatus.Degraded);

            // Shared by all instances: durable email queue and locks for background jobs.
            services.AddSingleton<IEmailQueue, RedisEmailQueue>();
            services.AddSingleton<IDistributedLock, RedisDistributedLock>();
        }
        else
        {
            services.AddSingleton<IEmailQueue, InMemoryEmailQueue>();
            services.AddSingleton<IDistributedLock, InProcessDistributedLock>();
        }

        return services;
    }
}
