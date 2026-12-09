using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using SupportDesk.Infrastructure.Persistence;
using SupportDesk.Infrastructure.Persistence.Seeding;

namespace SupportDesk.Tests.Api;

public sealed class DemoRefreshTests
{
    private static readonly DateTime Seeded = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DemoRefreshOptions EveryThreeHours = new() { RefreshAfterHours = 3, QuietMinutes = 30 };

    [Fact]
    public void A_refresh_is_never_due_when_turned_off() =>
        Assert.False(DemoDataRefresher.IsDue(new DemoRefreshOptions(), Seeded, Seeded, Seeded.AddDays(10)));

    [Fact]
    public void A_refresh_waits_until_the_seed_is_old_enough() =>
        Assert.False(DemoDataRefresher.IsDue(EveryThreeHours, Seeded, Seeded, Seeded.AddHours(3).AddMinutes(-1)));

    [Fact]
    public void A_refresh_waits_while_someone_is_still_making_changes() =>
        Assert.False(DemoDataRefresher.IsDue(EveryThreeHours, Seeded, Seeded.AddHours(5), Seeded.AddHours(5).AddMinutes(29)));

    [Fact]
    public void A_refresh_is_due_once_the_seed_is_old_and_the_data_has_been_quiet() =>
        Assert.True(DemoDataRefresher.IsDue(EveryThreeHours, Seeded, Seeded.AddHours(5), Seeded.AddHours(5).AddMinutes(30)));

    [Fact]
    public async Task Stale_demo_data_is_replaced_by_a_fresh_sample_set()
    {
        using var factory = new DemoFactory();
        using var client = factory.CreateClient();
        var sampleSize = await TotalAsync(client);
        var leftBehind = (int)(await client.CreateTicketAsync("Left behind by a visitor"))["id"]!;

        factory.Clock.Advance(TimeSpan.FromHours(4));

        // The background check runs once a minute of the test clock; each step moves the clock on by one tick.
        var refreshed = false;
        for (var attempt = 0; attempt < 100 && !refreshed; attempt++)
        {
            factory.Clock.Advance(TimeSpan.FromMinutes(1));
            refreshed = await TotalAsync(client) == sampleSize;
            if (!refreshed)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50));
            }
        }

        Assert.True(refreshed);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/tickets/{leftBehind}")).StatusCode);
        var next = await client.CreateTicketAsync("First ticket after the refresh");
        Assert.Equal(SupportDeskSeeder.FirstTicketId + sampleSize, (int)next["id"]!);
    }

    private static async Task<int> TotalAsync(HttpClient client) =>
        (int)(await (await client.GetAsync("/api/tickets?pageSize=1")).ReadAsync())["total"]!;

    private sealed class DemoFactory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Seeding:Enabled", "true");
            builder.UseSetting("Demo:RefreshAfterHours", "3");
        }
    }
}
