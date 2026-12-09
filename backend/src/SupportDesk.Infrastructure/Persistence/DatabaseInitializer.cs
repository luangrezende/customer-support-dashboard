using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SupportDesk.Infrastructure.Persistence.Seeding;

namespace SupportDesk.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SupportDeskDbContext>();

        // The database is a local SQLite file with a single schema version, so there is no upgrade path
        // that would justify maintaining migrations.
        await db.Database.EnsureCreatedAsync(cancellationToken);

        var seeding = scope.ServiceProvider.GetRequiredService<IOptions<SeedingOptions>>().Value;
        if (seeding.Enabled && !await db.Tickets.AnyAsync(cancellationToken))
        {
            var seeder = new SupportDeskSeeder(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
            await seeder.SeedAsync(cancellationToken);
        }
    }
}
