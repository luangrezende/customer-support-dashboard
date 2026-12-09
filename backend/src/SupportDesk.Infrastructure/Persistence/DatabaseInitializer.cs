using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SupportDesk.Infrastructure.Persistence.Seeding;

namespace SupportDesk.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services, bool reset = false, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SupportDeskDbContext>();
        var seeding = scope.ServiceProvider.GetRequiredService<IOptions<SeedingOptions>>().Value;

        if (reset || seeding.ResetOnStart)
        {
            await db.Database.EnsureDeletedAsync(cancellationToken);
        }

        // The database is a local SQLite file with a single schema version, so there is no upgrade path
        // that would justify maintaining migrations.
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (seeding.Enabled && !await db.SeedMarkers.AnyAsync(m => m.Name == SupportDeskSeeder.MarkerName, cancellationToken))
        {
            var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
            await new SupportDeskSeeder(db, clock).SeedAsync(cancellationToken);
        }
    }
}
