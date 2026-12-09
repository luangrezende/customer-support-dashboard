using System.Text.Json.Nodes;

namespace SupportDesk.Tests.Api;

// Four tickets at known times, observed at 2026-12-08 18:30 UTC:
//   T0 Medium, Technical, Ben    created 12-07 10:00  -> breached
//   T1 High, unassigned          created 12-08 12:00  -> at risk
//   T2 Low, Billing, Ana         created 12-08 14:00  -> on track
//   T3 Medium, Chloe, resolved   created 12-08 16:00  -> met
public sealed class SeededApiFactory : ApiFactory
{
    private readonly Lazy<Task<IReadOnlyList<int>>> _seeded;

    public SeededApiFactory() => _seeded = new(SeedAsync);

    public Task<IReadOnlyList<int>> EnsureSeededAsync() => _seeded.Value;

    private async Task<IReadOnlyList<int>> SeedAsync()
    {
        using var client = CreateClient();

        JsonNode t0 = await client.CreateTicketAsync("Export fails with an error", "Medium", "Technical", "Ben Carter");
        Clock.Advance(TimeSpan.FromHours(26));
        var t1 = await client.CreateTicketAsync("Login broken for the whole team", "High", customerName: "Sofia Almeida");
        Clock.Advance(TimeSpan.FromHours(2));
        var t2 = await client.CreateTicketAsync("Invoice question", "Low", "Billing", "Ana Souza", "Marcus Webb", "marcus@example.org");
        Clock.Advance(TimeSpan.FromHours(2));
        var t3 = await client.CreateTicketAsync("Dashboard at 100% CPU", "Medium", "Technical", "Chloe Martin");
        (await client.PatchAsync((int)t3["id"]!, """{"version":1,"status":"Resolved"}""")).EnsureSuccessStatusCode();
        Clock.Advance(TimeSpan.FromHours(2.5));

        return [(int)t0["id"]!, (int)t1["id"]!, (int)t2["id"]!, (int)t3["id"]!];
    }
}
