using Microsoft.Extensions.Options;
using SupportDesk.Infrastructure.Persistence;

namespace SupportDesk.Api;

// Checks once a minute whether the demo data is due for a refresh; see DemoDataRefresher for when that is.
internal sealed class DemoRefreshService(
    IServiceScopeFactory scopes,
    IOptions<DemoRefreshOptions> options,
    IOptions<SeedingOptions> seeding,
    TimeProvider clock,
    ILogger<DemoRefreshService> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!seeding.Value.Enabled || options.Value.RefreshAfterHours <= 0)
        {
            return;
        }

        using var timer = new PeriodicTimer(CheckInterval, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (await scope.ServiceProvider.GetRequiredService<DemoDataRefresher>().RefreshIfDueAsync(stoppingToken))
                {
                    logger.LogInformation("Demo data refreshed");
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // A failed refresh leaves the current data in place; the next check tries again.
                logger.LogError(exception, "Demo data refresh failed");
            }
        }
    }
}
