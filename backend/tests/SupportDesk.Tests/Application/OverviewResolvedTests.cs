using SupportDesk.Domain.Enums;
using SupportDesk.Tests.Support;
using static SupportDesk.Tests.Support.TestEnvironment;

namespace SupportDesk.Tests.Application;

// "Resolved today" and the trend's resolved series must be the same number: tickets whose current
// ResolvedAt falls on that UTC day, whether they were resolved or closed.
public sealed class OverviewResolvedTests : IDisposable
{
    private readonly TestEnvironment _env = new();

    public void Dispose() => _env.Dispose();

    [Theory]
    [InlineData(TicketStatus.Resolved)]
    [InlineData(TicketStatus.Closed)]
    public async Task A_ticket_resolved_or_closed_today_counts_in_both(TicketStatus status)
    {
        var ticket = await _env.CreateAsync();
        await _env.Tickets.UpdateAsync(ticket.Id, Patch(ticket.Version, status: Set<TicketStatus?>(status)), "Tester", CancellationToken.None);

        var overview = await _env.Tickets.GetOverviewAsync(CancellationToken.None);

        Assert.Equal(1, overview.ResolvedToday);
        Assert.Equal(1, overview.Trend[^1].Resolved);
    }

    [Fact]
    public async Task A_reopened_ticket_counts_in_neither()
    {
        var ticket = await _env.CreateAsync();
        var resolved = await _env.Tickets.UpdateAsync(ticket.Id, Patch(ticket.Version, status: Set<TicketStatus?>(TicketStatus.Resolved)), "Tester", CancellationToken.None);
        await _env.Tickets.UpdateAsync(ticket.Id, Patch(resolved.Value.Version, status: Set<TicketStatus?>(TicketStatus.Open)), "Tester", CancellationToken.None);

        var overview = await _env.Tickets.GetOverviewAsync(CancellationToken.None);

        Assert.Equal(0, overview.ResolvedToday);
        Assert.Equal(0, overview.Trend[^1].Resolved);
    }

    [Fact]
    public async Task A_ticket_resolved_on_an_earlier_day_counts_on_that_day_only()
    {
        var ticket = await _env.CreateAsync();
        _env.Clock.Advance(TimeSpan.FromHours(1));
        await _env.Tickets.UpdateAsync(ticket.Id, Patch(ticket.Version, status: Set<TicketStatus?>(TicketStatus.Closed)), "Tester", CancellationToken.None);
        _env.Clock.Advance(TimeSpan.FromDays(2));

        var overview = await _env.Tickets.GetOverviewAsync(CancellationToken.None);

        Assert.Equal(0, overview.ResolvedToday);
        Assert.Equal(1, overview.Trend[^3].Resolved);
        Assert.Equal(0, overview.Trend[^1].Resolved);
    }
}
