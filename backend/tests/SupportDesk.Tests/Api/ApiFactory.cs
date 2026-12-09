using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace SupportDesk.Tests.Api;

// Each factory gets its own SQLite file and clock, so test classes cannot see each other's data.
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"supportdesk-tests-{Guid.NewGuid():N}.db");

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:SupportDesk", $"Data Source={_databasePath}");
        builder.UseSetting("Seeding:Enabled", "false");
        builder.UseSetting("Assist:Mode", "Rules");
        // Every TestServer request comes from one address, so the shared budgets must never get in the way;
        // the rate limit tests lower them on a derived host.
        UnlimitedApi(builder);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    internal static void UnlimitedApi(IWebHostBuilder builder)
    {
        foreach (var budget in new[] { "Reads", "Writes" })
        {
            builder.UseSetting($"RateLimiting:{budget}:PermitLimit", "1000000");
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { _databasePath, _databasePath + "-shm", _databasePath + "-wal" })
        {
            File.Delete(path);
        }
    }
}
