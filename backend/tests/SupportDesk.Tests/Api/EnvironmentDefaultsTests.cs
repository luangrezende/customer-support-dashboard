using SupportDesk.Api;

namespace SupportDesk.Tests.Api;

public sealed class EnvironmentDefaultsTests
{
    [Theory]
    [InlineData("Development", true)]
    [InlineData("Production", false)]
    public async Task Sample_tickets_are_seeded_only_in_development(string environment, bool seeded)
    {
        using var factory = new EnvironmentFactory(environment);
        using var client = factory.CreateClient();

        var page = await (await client.GetAsync("/api/tickets")).ReadAsync();

        Assert.Equal(seeded, (int)page["total"]! > 0);
    }

    [Fact]
    public void Resetting_the_database_is_refused_outside_development()
    {
        var failure = Assert.Throws<InvalidOperationException>(() => StartupGuards.EnsureResetAllowed(isDevelopment: false, resetRequested: true));

        Assert.Contains("Development", failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Resetting_is_allowed_in_development_and_when_not_requested(bool isDevelopment, bool resetRequested)
    {
        StartupGuards.EnsureResetAllowed(isDevelopment, resetRequested);
    }

    [Fact]
    public void The_reset_on_start_setting_stops_a_production_host()
    {
        using var factory = new EnvironmentFactory("Production", new Dictionary<string, string?> { ["Seeding:ResetOnStart"] = "true" });

        var failure = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("Development", Messages(failure), StringComparison.Ordinal);
    }

    internal static string Messages(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            messages.Add(current.Message);
        }

        return string.Join(" | ", messages);
    }
}
