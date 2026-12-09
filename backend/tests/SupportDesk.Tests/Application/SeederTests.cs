using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Persistence.Seeding;
using SupportDesk.Infrastructure.Team;

namespace SupportDesk.Tests.Application;

// The demo data must read as an ordinary working week at any time of day.
public sealed class SeederTests
{
    private const int TrendDays = 7;

    public static TheoryData<int, int> Moments => new()
    {
        { 2, 30 }, { 9, 0 }, { 12, 0 }, { 15, 30 }, { 19, 0 }, { 23, 30 },
    };

    private static DateTime At(int hour, int minute) => new(2026, 12, 8, hour, minute, 0, DateTimeKind.Utc);

    [Theory]
    [MemberData(nameof(Moments))]
    public void The_backlog_is_mostly_on_track_with_a_few_late_and_at_risk_tickets(int hour, int minute)
    {
        var now = At(hour, minute);
        var active = SupportDeskSeeder.BuildAll(now).Where(t => !t.IsTerminal).ToList();

        Assert.InRange(active.Count, 20, 28);
        Assert.InRange(active.Count(t => t.GetSlaState(now) == SlaState.Breached), 3, 5);
        Assert.InRange(active.Count(t => t.GetSlaState(now) == SlaState.AtRisk), 3, 5);
        Assert.InRange(active.Count(t => t.Assignee is null), 3, 6);
        Assert.True(active.Count(t => t.GetSlaState(now) == SlaState.OnTrack) > active.Count / 2);
    }

    [Fact]
    public void Every_agent_has_open_work_and_the_loads_differ()
    {
        var now = At(12, 0);
        var loads = new MockTeamDirectory().Members
            .Select(name => SupportDeskSeeder.BuildAll(now).Count(t => !t.IsTerminal && t.Assignee == name))
            .ToList();

        Assert.All(loads, load => Assert.True(load > 0));
        Assert.True(loads.Distinct().Count() >= 3);
    }

    [Theory]
    [MemberData(nameof(Moments))]
    public void Arrivals_and_resolutions_are_steady_across_the_week(int hour, int minute)
    {
        var now = At(hour, minute);
        var tickets = SupportDeskSeeder.BuildAll(now);
        var firstDay = now.Date.AddDays(1 - TrendDays);

        var created = tickets.Count(t => t.CreatedAt >= firstDay);
        var resolved = tickets.SelectMany(t => t.Events).Count(IsResolution(firstDay));
        var createdPerDay = Enumerable.Range(1, TrendDays - 1)
            .Select(offset => tickets.Count(t => t.CreatedAt.Date == now.Date.AddDays(-offset)))
            .ToList();
        var resolvedPerDay = Enumerable.Range(0, TrendDays)
            .Select(offset => tickets.SelectMany(t => t.Events).Count(e => IsResolution(firstDay)(e) && e.At.Date == firstDay.AddDays(offset)))
            .ToList();

        Assert.All(createdPerDay, count => Assert.InRange(count, 4, 10));
        Assert.True(resolved >= created * 0.75, $"{resolved} resolved against {created} created");
        Assert.True(resolved <= created, $"{resolved} resolved against {created} created");
        // Today can legitimately be empty early in the day, so only the days before it must have resolutions.
        Assert.All(resolvedPerDay.Take(TrendDays - 1), count => Assert.True(count > 0, string.Join(",", resolvedPerDay)));
        Assert.Contains(tickets, t => t.CreatedAt < firstDay);
        Assert.True(tickets.Min(t => t.CreatedAt) >= now.Date.AddDays(-10));
    }

    [Fact]
    public void Finished_tickets_carry_their_history_and_nothing_is_dated_in_the_future()
    {
        var now = At(12, 0);
        var tickets = SupportDeskSeeder.BuildAll(now);

        foreach (var ticket in tickets.Where(t => t.IsTerminal))
        {
            var resolution = Assert.Single(ticket.Events.Where(IsResolution(DateTime.MinValue)).ToList());
            Assert.Equal(ticket.ResolvedAt, resolution.At);
            Assert.True(resolution.At > ticket.CreatedAt);
        }

        Assert.All(tickets, t => Assert.True(t.CreatedAt < now && t.UpdatedAt <= now));
        Assert.All(tickets.SelectMany(t => t.Events), e => Assert.True(e.At <= now));
    }

    [Fact]
    public void Titles_are_unique_and_customers_vary_in_how_they_can_be_reached()
    {
        var tickets = SupportDeskSeeder.BuildAll(At(12, 0));

        Assert.Equal(tickets.Count, tickets.Select(t => t.Title).Distinct().Count());
        Assert.Contains(tickets, t => t.CustomerName is not null && t.CustomerEmail is null);
        Assert.Contains(tickets, t => t.CustomerName is null && t.CustomerEmail is not null);
        Assert.True(tickets.Count(t => t.CustomerName is not null && t.CustomerEmail is not null) > tickets.Count * 0.7);
        Assert.All(tickets, t => Assert.True(t.CustomerName is not null || t.CustomerEmail is not null));
    }

    private static Func<TicketEvent, bool> IsResolution(DateTime since) =>
        e => e.Kind == TicketEventKind.Updated && e.Field == "status" && e.To == nameof(TicketStatus.Resolved) && e.At >= since;
}
