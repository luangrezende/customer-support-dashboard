using Microsoft.Extensions.Diagnostics.HealthChecks;
using SupportDesk.Infrastructure.Persistence;

namespace SupportDesk.Api.Http;

internal sealed class DatabaseHealthCheck(SupportDeskDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The database cannot be reached.");
}
