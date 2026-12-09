using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;
using SupportDesk.Domain.Sla;

namespace SupportDesk.Tests.Domain;

public sealed class SlaPolicyTests
{
    private static readonly DateTime Created = new(2026, 12, 8, 8, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(TicketPriority.High, 8)]
    [InlineData(TicketPriority.Medium, 24)]
    [InlineData(TicketPriority.Low, 72)]
    public void Due_date_is_creation_plus_the_target_for_the_priority(TicketPriority priority, int hours) =>
        Assert.Equal(Created.AddHours(hours), SlaPolicy.DueAt(Created, priority));

    [Fact]
    public void Plenty_of_time_left_is_on_track()
    {
        var due = SlaPolicy.DueAt(Created, TicketPriority.High);

        Assert.Equal(SlaState.OnTrack, SlaPolicy.Evaluate(Created, due, null, Created.AddHours(1)));
    }

    [Fact]
    public void Exactly_a_quarter_of_the_window_left_is_at_risk()
    {
        var due = SlaPolicy.DueAt(Created, TicketPriority.High);

        Assert.Equal(SlaState.AtRisk, SlaPolicy.Evaluate(Created, due, null, due.AddHours(-2)));
    }

    [Fact]
    public void Just_over_a_quarter_of_the_window_left_is_still_on_track()
    {
        var due = SlaPolicy.DueAt(Created, TicketPriority.High);

        Assert.Equal(SlaState.OnTrack, SlaPolicy.Evaluate(Created, due, null, due.AddHours(-2).AddSeconds(-1)));
    }

    [Fact]
    public void The_deadline_itself_is_not_yet_breached()
    {
        var due = SlaPolicy.DueAt(Created, TicketPriority.Medium);

        Assert.Equal(SlaState.AtRisk, SlaPolicy.Evaluate(Created, due, null, due));
        Assert.Equal(SlaState.Breached, SlaPolicy.Evaluate(Created, due, null, due.AddSeconds(1)));
    }

    [Fact]
    public void Resolving_by_the_deadline_meets_the_sla_and_resolving_late_breaches_it()
    {
        var due = SlaPolicy.DueAt(Created, TicketPriority.Low);
        var now = due.AddDays(10);

        Assert.Equal(SlaState.Met, SlaPolicy.Evaluate(Created, due, due, now));
        Assert.Equal(SlaState.Breached, SlaPolicy.Evaluate(Created, due, due.AddSeconds(1), now));
    }

    [Fact]
    public void Raising_the_priority_brings_the_deadline_forward()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.Medium, Created);

        ticket.SetPriority(TicketPriority.High);

        Assert.Equal(Created.AddHours(8), ticket.DueAt);
    }

    [Fact]
    public void Lowering_the_priority_never_extends_the_deadline()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.High, Created);

        ticket.SetPriority(TicketPriority.Low);

        Assert.Equal(Created.AddHours(8), ticket.DueAt);
    }

    [Fact]
    public void Reopening_clears_the_resolution_time_and_keeps_the_deadline()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.Medium, Created);
        var due = ticket.DueAt;

        ticket.SetStatus(TicketStatus.Resolved, Created.AddHours(2));
        ticket.SetStatus(TicketStatus.Open, Created.AddHours(3));

        Assert.Null(ticket.ResolvedAt);
        Assert.Equal(due, ticket.DueAt);
    }

    [Fact]
    public void Closing_a_resolved_ticket_keeps_the_original_resolution_time()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.Medium, Created);
        var resolvedAt = Created.AddHours(2);

        ticket.SetStatus(TicketStatus.Resolved, resolvedAt);
        ticket.SetStatus(TicketStatus.Closed, Created.AddHours(5));

        Assert.Equal(resolvedAt, ticket.ResolvedAt);
    }

    // The query form drives the SLA filter in SQL; it must agree with Evaluate for every state.
    [Theory]
    [InlineData(TicketPriority.High)]
    [InlineData(TicketPriority.Medium)]
    [InlineData(TicketPriority.Low)]
    public void The_query_expression_agrees_with_Evaluate(TicketPriority priority)
    {
        var target = SlaPolicy.TargetFor(priority);
        double[] nowShares = [0, 0.5, 0.74, 0.75, 0.76, 1, 1.01, 3];
        double?[] resolvedShares = [null, 0.2, 1, 1.5];

        foreach (var nowShare in nowShares)
        {
            foreach (var resolvedShare in resolvedShares)
            {
                var ticket = Ticket.Create("Title", "Description", priority, Created);
                if (resolvedShare is { } share)
                {
                    ticket.SetStatus(TicketStatus.Resolved, Created + (target * share));
                }

                var now = Created + (target * nowShare);
                var expected = ticket.GetSlaState(now);

                foreach (var state in Enum.GetValues<SlaState>())
                {
                    var matches = SlaPolicy.Matching([state], now).Compile()(ticket);
                    Assert.Equal(state == expected, matches);
                }
            }
        }
    }

    [Fact]
    public void Reprioritizing_a_resolved_ticket_changes_the_priority_but_not_the_deadline()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.Low, Created);
        ticket.SetStatus(TicketStatus.Resolved, Created.AddHours(30));
        var due = ticket.DueAt;

        ticket.SetPriority(TicketPriority.High);

        Assert.Equal(TicketPriority.High, ticket.Priority);
        Assert.Equal(due, ticket.DueAt);
        Assert.Equal(SlaState.Met, ticket.GetSlaState(Created.AddDays(30)));
    }

    [Fact]
    public void Reprioritizing_a_closed_ticket_does_not_move_the_deadline_either()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.Medium, Created);
        ticket.SetStatus(TicketStatus.Closed, Created.AddHours(1));

        ticket.SetPriority(TicketPriority.High);

        Assert.Equal(Created.AddHours(24), ticket.DueAt);
        Assert.Equal(SlaPolicy.AtRiskFrom(Created, ticket.DueAt), ticket.AtRiskFrom);
    }

    [Fact]
    public void Reopening_a_ticket_whose_priority_was_raised_while_resolved_applies_the_new_target()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.Low, Created);
        ticket.SetStatus(TicketStatus.Resolved, Created.AddHours(1));
        ticket.SetPriority(TicketPriority.High);

        ticket.SetStatus(TicketStatus.Open, Created.AddHours(2));

        Assert.Equal(Created.AddHours(8), ticket.DueAt);
        Assert.Equal(SlaPolicy.AtRiskFrom(Created, ticket.DueAt), ticket.AtRiskFrom);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public void Reopening_after_a_priority_was_lowered_keeps_the_earlier_deadline()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.High, Created);
        ticket.SetStatus(TicketStatus.Closed, Created.AddHours(1));
        ticket.SetPriority(TicketPriority.Low);

        ticket.SetStatus(TicketStatus.InProgress, Created.AddHours(2));

        Assert.Equal(Created.AddHours(8), ticket.DueAt);
    }

    [Fact]
    public void The_at_risk_threshold_is_a_quarter_of_the_window_the_ticket_actually_runs_on()
    {
        var ticket = Ticket.Create("Title", "Description", TicketPriority.High, Created);
        ticket.SetPriority(TicketPriority.Low);

        // The window stays 8h, so the last quarter starts after 6h, not after the Low target's 54h.
        Assert.Equal(SlaState.OnTrack, ticket.GetSlaState(Created.AddHours(1)));
        Assert.Equal(SlaState.OnTrack, ticket.GetSlaState(Created.AddHours(6).AddSeconds(-1)));
        Assert.Equal(SlaState.AtRisk, ticket.GetSlaState(Created.AddHours(6)));
        Assert.Equal(Created.AddHours(6), ticket.AtRiskFrom);
    }

    // Tickets whose priority changed, resolved or not, must still agree between the two forms.
    [Theory]
    [InlineData(TicketPriority.High, TicketPriority.Low)]
    [InlineData(TicketPriority.Low, TicketPriority.High)]
    [InlineData(TicketPriority.Medium, TicketPriority.High)]
    [InlineData(TicketPriority.Medium, TicketPriority.Low)]
    public void The_query_expression_agrees_with_Evaluate_for_a_reprioritized_ticket(TicketPriority from, TicketPriority to)
    {
        foreach (var resolveAfterHours in new double?[] { null, 2, 40 })
        {
            var ticket = Ticket.Create("Title", "Description", from, Created);
            ticket.Assignee = "Ana Souza";
            if (resolveAfterHours is { } hours)
            {
                ticket.SetStatus(TicketStatus.Resolved, Created.AddHours(hours));
            }

            ticket.SetPriority(to);

            foreach (var offset in new double[] { 0, 1, 5.99, 6, 6.01, 8, 8.01, 17.99, 18, 24, 24.01, 53.99, 54, 72, 100 })
            {
                var now = Created.AddHours(offset);
                var expected = ticket.GetSlaState(now);

                foreach (var state in Enum.GetValues<SlaState>())
                {
                    Assert.Equal(state == expected, SlaPolicy.Matching([state], now).Compile()(ticket));
                }

                var needsAttention = ticket.ResolvedAt is null && expected is SlaState.AtRisk or SlaState.Breached;
                Assert.Equal(needsAttention, SlaPolicy.NeedsAttention(now).Compile()(ticket));
            }
        }
    }
}
