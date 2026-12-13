using Application.Abstractions.Locking;
using Application.Interfaces;

namespace WebApi.BackgroundServices;

/// <summary>
/// Every minute expires unpaid orders older than the reservation time and releases their tickets.
/// A distributed lock (Redis when configured) makes sure only one API instance runs the job at a time.
/// </summary>
public class OrderExpirationService(
    IServiceScopeFactory serviceScopeFactory,
    IDistributedLock distributedLock,
    ILogger<OrderExpirationService> logger) : BackgroundService
{
    private const string LockName = "order-expiration";
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                // The lock expires before the next tick, so a crashed instance never blocks the job for long.
                await using var handle = await distributedLock.TryAcquireAsync(LockName, Interval - TimeSpan.FromSeconds(5), stoppingToken);
                if (handle is null)
                {
                    logger.LogDebug("Order expiration skipped: another instance holds the lock.");
                    continue;
                }

                await using var scope = serviceScopeFactory.CreateAsyncScope();
                var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
                var expired = await orderService.ExpireOverdueAsync(stoppingToken);
                if (expired > 0)
                {
                    logger.LogInformation("Expired {Count} unpaid order(s).", expired);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Failed to expire pending orders.");
            }
        }
    }
}
