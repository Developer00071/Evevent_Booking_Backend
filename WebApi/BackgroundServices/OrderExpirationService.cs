using Application.Interfaces;

namespace WebApi.BackgroundServices;

/// <summary>Every minute expires unpaid orders older than the reservation time and releases their tickets.</summary>
public class OrderExpirationService(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<OrderExpirationService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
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
