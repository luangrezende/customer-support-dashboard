using System.Text.Json.Nodes;

namespace SupportDesk.Tests.Api;

public sealed class TicketListApiTests : IClassFixture<SeededApiFactory>, IAsyncLifetime
{
    private readonly SeededApiFactory _factory;
    private readonly HttpClient _client;
    private IReadOnlyList<int> _ids = [];

    public TicketListApiTests(SeededApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync() => _ids = await _factory.EnsureSeededAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static int IndexOf(IReadOnlyList<int> ids, int id) => ids.ToList().IndexOf(id);

    private async Task<string> ListAsync(string query)
    {
        var page = await (await _client.GetAsync($"/api/tickets?{query}")).ReadAsync();

        return page["items"]!.AsArray().Select(item => IndexOf(_ids, (int)item!["id"]!)).Aggregate("", (text, index) => text.Length == 0 ? $"{index}" : $"{text},{index}");
    }

    [Fact]
    public async Task Default_order_is_newest_first_and_reports_the_total()
    {
        var page = await (await _client.GetAsync("/api/tickets")).ReadAsync();

        Assert.Equal(4, (int)page["total"]!);
        Assert.Equal(1, (int)page["page"]!);
        Assert.Equal(25, (int)page["pageSize"]!);
        Assert.Equal([3, 2, 1, 0], page["items"]!.AsArray().Select(item => IndexOf(_ids, (int)item!["id"]!)));
    }

    [Fact]
    public async Task Items_carry_the_summary_fields_without_the_description()
    {
        var page = await (await _client.GetAsync("/api/tickets?q=export")).ReadAsync();
        var item = page["items"]![0]!.AsObject();

        Assert.Equal("breached", (string)item["slaState"]!);
        Assert.Equal("Medium", (string)item["priority"]!);
        Assert.False(item.ContainsKey("description"));
        Assert.True(item.ContainsKey("commentCount"));
        Assert.EndsWith("Z", (string)item["createdAt"]!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Repeated_filters_are_combined_with_or_within_a_field_and_and_across_fields()
    {
        Assert.Equal("0,2", await ListAsync("priority=Low&priority=Medium&status=Open&sort=createdAt&dir=asc"));
        Assert.Equal("3", await ListAsync("status=Resolved"));
        Assert.Equal("3,0", await ListAsync("category=Technical"));
    }

    [Fact]
    public async Task Sorting_by_priority_follows_the_business_order_with_the_nearest_deadline_first_within_a_priority()
    {
        // T0 and T3 are both Medium; T0 is due first, so it leads in both directions.
        Assert.Equal("2,0,3,1", await ListAsync("sort=priority&dir=asc"));
        Assert.Equal("1,0,3,2", await ListAsync("sort=priority&dir=desc"));
    }

    [Fact]
    public async Task Paging_returns_the_requested_slice_and_the_full_total()
    {
        var page = await (await _client.GetAsync("/api/tickets?pageSize=2&page=2")).ReadAsync();

        Assert.Equal(4, (int)page["total"]!);
        Assert.Equal([1, 0], page["items"]!.AsArray().Select(item => IndexOf(_ids, (int)item!["id"]!)));
    }

    [Theory]
    [InlineData("pageSize=101")]
    [InlineData("page=0")]
    [InlineData("status=Bogus")]
    [InlineData("sort=title")]
    public async Task Invalid_query_values_are_a_validation_error(string query)
    {
        var response = await _client.GetAsync($"/api/tickets?{query}");
        var problem = await response.ReadAsync();

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", (string)problem["code"]!);
        Assert.NotNull(problem["errors"]);
    }

    [Fact]
    public async Task Text_search_is_case_insensitive_and_treats_wildcards_literally()
    {
        Assert.Equal("2", await ListAsync("q=MARCUS"));
        Assert.Equal("2", await ListAsync("q=marcus@example.org"));
        Assert.Equal("3", await ListAsync("q=100%25"));
        Assert.Equal("", await ListAsync("q=%25%25"));
    }

    [Fact]
    public async Task Assignee_filter_accepts_a_name_or_unassigned()
    {
        Assert.Equal("0", await ListAsync("assignee=Ben%20Carter"));
        Assert.Equal("1", await ListAsync("assignee=unassigned"));
    }

    [Fact]
    public async Task The_sla_filter_is_applied_before_paging()
    {
        Assert.Equal("0", await ListAsync("sla=breached"));
        Assert.Equal("1", await ListAsync("sla=atRisk"));
        Assert.Equal("3", await ListAsync("sla=met"));
        Assert.Equal("3,0", await ListAsync("sla=met&sla=breached&sort=createdAt&dir=desc"));

        var page = await (await _client.GetAsync("/api/tickets?sla=atRisk&sla=onTrack&sla=breached&pageSize=1&page=2")).ReadAsync();
        Assert.Equal(3, (int)page["total"]!);
        Assert.Single(page["items"]!.AsArray());
    }

    [Fact]
    public async Task Attention_lists_active_tickets_that_are_late_at_risk_or_urgent_and_unowned()
    {
        Assert.Equal("1,0", await ListAsync("attention=true&sort=createdAt&dir=desc"));
        Assert.Equal("0", await ListAsync("attention=true&priority=Medium"));
    }

    [Fact]
    public async Task Date_filters_are_inclusive_whole_utc_days()
    {
        Assert.Equal("3,2,1", await ListAsync("createdFrom=2026-12-08&createdTo=2026-12-08"));
        Assert.Equal("0", await ListAsync("createdTo=2026-12-07"));
        Assert.Equal("3", await ListAsync("resolvedFrom=2026-12-08&resolvedTo=2026-12-08"));
        Assert.Equal("", await ListAsync("resolvedTo=2026-12-07"));
    }

    [Fact]
    public async Task Overview_counts_match_the_filters_and_include_workload_and_trend()
    {
        var overview = await (await _client.GetAsync("/api/tickets/overview")).ReadAsync();

        Assert.Equal(3, (int)overview["open"]!);
        Assert.Equal(0, (int)overview["inProgress"]!);
        Assert.Equal(1, (int)overview["resolvedToday"]!);
        Assert.Equal(3, (int)overview["createdToday"]!);
        Assert.Equal(1, (int)overview["unassigned"]!);
        Assert.Equal(1, (int)overview["atRisk"]!);
        Assert.Equal(1, (int)overview["breached"]!);
        Assert.Equal(2, (int)overview["needsAttention"]!);
        Assert.Equal(1, (int)overview["byPriority"]!["high"]!);

        var workload = overview["workload"]!.AsArray();
        Assert.Equal(6, workload.Count);
        Assert.Equal("Ben Carter", (string)workload[1]!["assignee"]!);
        Assert.Equal(1, (int)workload[1]!["breached"]!);
        Assert.Null(workload[5]!["assignee"]);
        Assert.Equal(1, (int)workload[5]!["open"]!);

        var trend = overview["trend"]!.AsArray();
        Assert.Equal(7, trend.Count);
        Assert.Equal("2026-12-02", (string)trend[0]!["date"]!);
        Assert.Equal("2026-12-08", (string)trend[6]!["date"]!);
        Assert.Equal(3, (int)trend[6]!["created"]!);
        Assert.Equal(1, (int)trend[5]!["created"]!);
        Assert.Equal(1, (int)trend[6]!["resolved"]!);
    }
}
