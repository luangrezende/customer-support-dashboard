using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Enums;
using SupportDesk.Tests.Support;
using static SupportDesk.Tests.Support.TestEnvironment;

namespace SupportDesk.Tests.Application;

public sealed class TicketServiceTests : IDisposable
{
    private readonly TestEnvironment _env = new();

    public void Dispose() => _env.Dispose();

    [Fact]
    public async Task Creating_a_ticket_records_a_created_event_for_the_actor()
    {
        var ticket = await _env.CreateAsync();

        var created = Assert.Single(ticket.History);
        Assert.Equal(TicketEventKind.Created, created.Kind);
        Assert.Equal("Tester", created.Actor);
        Assert.Equal(1, ticket.Version);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal(ticket.CreatedAt.AddHours(24), ticket.DueAt);
    }

    [Fact]
    public async Task An_update_writes_one_event_per_changed_field()
    {
        var ticket = await _env.CreateAsync();
        _env.Clock.Advance(TimeSpan.FromMinutes(5));

        var result = await _env.Tickets.UpdateAsync(
            ticket.Id,
            Patch(ticket.Version, status: Set<TicketStatus?>(TicketStatus.InProgress), priority: Set<TicketPriority?>(TicketPriority.High), assignee: Text("Ana Souza")),
            "Ben Carter",
            CancellationToken.None);

        var updated = result.Value;
        Assert.Equal(2, updated.Version);
        var changes = updated.History.Where(e => e.Kind == TicketEventKind.Updated).ToDictionary(e => e.Field!);
        Assert.Equal(["assignee", "priority", "status"], changes.Keys.Order());
        Assert.Equal(("Open", "InProgress"), (changes["status"].From, changes["status"].To));
        Assert.Equal(("Medium", "High"), (changes["priority"].From, changes["priority"].To));
        Assert.Equal((null, "Ana Souza"), (changes["assignee"].From, changes["assignee"].To));
        Assert.All(changes.Values, e => Assert.Equal("Ben Carter", e.Actor));
    }

    [Fact]
    public async Task A_stale_version_is_a_conflict_that_reports_the_current_version()
    {
        var ticket = await _env.CreateAsync();
        await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, title: Text("A new title")), "Tester", CancellationToken.None);

        var stale = await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, title: Text("Another title")), "Tester", CancellationToken.None);

        Assert.False(stale.IsSuccess);
        Assert.Equal(ErrorCodes.TicketVersionConflict, stale.Error.Code);
        Assert.Equal(2, stale.Error.Extensions!["currentVersion"]);
    }

    [Fact]
    public async Task An_update_that_changes_nothing_keeps_the_version_and_writes_no_events()
    {
        var ticket = await _env.CreateAsync(priority: TicketPriority.Medium);

        var result = await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, priority: Set<TicketPriority?>(TicketPriority.Medium)), "Tester", CancellationToken.None);

        Assert.Equal(1, result.Value.Version);
        Assert.Single(result.Value.History);
    }

    [Fact]
    public async Task Resolving_sets_resolvedAt_and_reopening_clears_it()
    {
        var ticket = await _env.CreateAsync();
        _env.Clock.Advance(TimeSpan.FromHours(1));

        var resolved = (await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, status: Set<TicketStatus?>(TicketStatus.Resolved)), "Tester", CancellationToken.None)).Value;
        Assert.Equal(_env.Now, resolved.ResolvedAt);
        Assert.Equal(SlaState.Met, resolved.SlaState);

        _env.Clock.Advance(TimeSpan.FromHours(1));
        var reopened = (await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(2, status: Set<TicketStatus?>(TicketStatus.Open)), "Tester", CancellationToken.None)).Value;
        Assert.Null(reopened.ResolvedAt);
        Assert.Equal(ticket.DueAt, reopened.DueAt);
    }

    [Fact]
    public async Task Null_assignee_unassigns_and_a_blank_one_is_rejected()
    {
        var ticket = await _env.CreateAsync(assignee: "Ana Souza");

        var blank = await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, assignee: Text("  ")), "Tester", CancellationToken.None);
        Assert.Equal(ErrorCodes.ValidationFailed, blank.Error.Code);
        Assert.Contains("assignee", blank.Error.Details!.Keys);

        var cleared = await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, assignee: Text(null)), "Tester", CancellationToken.None);
        Assert.Null(cleared.Value.Assignee);
    }

    [Fact]
    public async Task Lowering_the_priority_does_not_extend_the_deadline()
    {
        var ticket = await _env.CreateAsync(priority: TicketPriority.High);

        var result = await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, priority: Set<TicketPriority?>(TicketPriority.Low)), "Tester", CancellationToken.None);

        Assert.Equal(ticket.DueAt, result.Value.DueAt);
    }

    [Fact]
    public async Task Bulk_update_changes_every_ticket_and_returns_their_new_state()
    {
        var first = await _env.CreateAsync("First ticket");
        var second = await _env.CreateAsync("Second ticket");

        var result = await _env.Tickets.BulkUpdateAsync(
            new BulkUpdateRequest([new(first.Id, 1), new(second.Id, 1)], Set<TicketStatus?>(TicketStatus.InProgress), default, Text("Emma Wilson")),
            "Tester",
            CancellationToken.None);

        Assert.All(result.Value.Updated, t =>
        {
            Assert.Equal(2, t.Version);
            Assert.Equal(TicketStatus.InProgress, t.Status);
            Assert.Equal("Emma Wilson", t.Assignee);
        });
    }

    [Fact]
    public async Task Bulk_update_is_all_or_nothing_when_one_version_is_stale()
    {
        var first = await _env.CreateAsync("First ticket");
        var second = await _env.CreateAsync("Second ticket");
        await _env.Tickets.UpdateAsync(second.Id, Patch(1, title: Text("Second ticket, edited")), "Tester", CancellationToken.None);

        var result = await _env.Tickets.BulkUpdateAsync(
            new BulkUpdateRequest([new(first.Id, 1), new(second.Id, 1)], Set<TicketStatus?>(TicketStatus.Closed), default, default),
            "Tester",
            CancellationToken.None);

        Assert.Equal(ErrorCodes.TicketVersionConflict, result.Error.Code);
        Assert.Equal(new[] { second.Id }, (IReadOnlyList<int>)result.Error.Extensions!["conflicts"]);
        Assert.Equal(TicketStatus.Open, (await _env.Tickets.GetAsync(first.Id, CancellationToken.None)).Value.Status);
    }

    [Fact]
    public async Task Bulk_update_reports_unknown_tickets()
    {
        var first = await _env.CreateAsync();

        var result = await _env.Tickets.BulkUpdateAsync(
            new BulkUpdateRequest([new(first.Id, 1), new(9999, 1)], Set<TicketStatus?>(TicketStatus.Closed), default, default),
            "Tester",
            CancellationToken.None);

        Assert.Equal(ErrorCodes.TicketNotFound, result.Error.Code);
        Assert.Equal(new[] { 9999 }, (IReadOnlyList<int>)result.Error.Extensions!["missing"]);
    }

    [Fact]
    public async Task Delete_requires_the_current_version()
    {
        var ticket = await _env.CreateAsync();

        Assert.Equal(ErrorCodes.ValidationFailed, (await _env.Tickets.DeleteAsync(ticket.Id, null, CancellationToken.None)).Error.Code);
        Assert.Equal(ErrorCodes.TicketVersionConflict, (await _env.Tickets.DeleteAsync(ticket.Id, 7, CancellationToken.None)).Error.Code);
        Assert.True((await _env.Tickets.DeleteAsync(ticket.Id, 1, CancellationToken.None)).IsSuccess);
        Assert.Equal(ErrorCodes.TicketNotFound, (await _env.Tickets.GetAsync(ticket.Id, CancellationToken.None)).Error.Code);
    }

    [Fact]
    public async Task Comments_use_the_actor_as_author_and_leave_the_ticket_version_alone()
    {
        var ticket = await _env.CreateAsync();

        var comment = (await _env.Comments.AddAsync(ticket.Id, new(" Looking into it "), "Chloe Martin", CancellationToken.None)).Value;
        var detail = (await _env.Tickets.GetAsync(ticket.Id, CancellationToken.None)).Value;

        Assert.Equal("Chloe Martin", comment.Author);
        Assert.Equal("Looking into it", comment.Body);
        Assert.Equal(1, detail.Version);
        Assert.Contains(detail.History, e => e.Kind == TicketEventKind.Commented && e.Actor == "Chloe Martin");

        Assert.True((await _env.Comments.DeleteAsync(ticket.Id, comment.Id, "Chloe Martin", CancellationToken.None)).IsSuccess);
        Assert.Equal(ErrorCodes.CommentNotFound, (await _env.Comments.DeleteAsync(ticket.Id, comment.Id, "Chloe Martin", CancellationToken.None)).Error.Code);
        Assert.Contains(
            (await _env.Tickets.GetAsync(ticket.Id, CancellationToken.None)).Value.History,
            e => e.Kind == TicketEventKind.DeletedComment);
    }

    [Fact]
    public async Task Reprioritizing_a_resolved_ticket_keeps_the_deadline_and_the_met_sla()
    {
        var ticket = await _env.CreateAsync(priority: TicketPriority.Low);
        _env.Clock.Advance(TimeSpan.FromHours(2));
        var resolved = (await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, status: Set<TicketStatus?>(TicketStatus.Resolved)), "Tester", CancellationToken.None)).Value;
        _env.Clock.Advance(TimeSpan.FromHours(5));

        var result = (await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(resolved.Version, priority: Set<TicketPriority?>(TicketPriority.High)), "Tester", CancellationToken.None)).Value;

        Assert.Equal(TicketPriority.High, result.Priority);
        Assert.Equal(ticket.DueAt, result.DueAt);
        Assert.Equal(SlaState.Met, result.SlaState);
    }

    [Fact]
    public async Task Resolving_and_raising_the_priority_in_one_request_leaves_the_deadline_alone()
    {
        var ticket = await _env.CreateAsync(priority: TicketPriority.Low);
        _env.Clock.Advance(TimeSpan.FromHours(12));

        var result = (await _env.Tickets.UpdateAsync(
            ticket.Id,
            Patch(1, status: Set<TicketStatus?>(TicketStatus.Resolved), priority: Set<TicketPriority?>(TicketPriority.High)),
            "Tester",
            CancellationToken.None)).Value;

        Assert.Equal(ticket.DueAt, result.DueAt);
        Assert.Equal(SlaState.Met, result.SlaState);
    }

    [Fact]
    public async Task Reopening_and_raising_the_priority_in_one_request_brings_the_deadline_forward()
    {
        var ticket = await _env.CreateAsync(priority: TicketPriority.Low);
        _env.Clock.Advance(TimeSpan.FromHours(1));
        var resolved = (await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, status: Set<TicketStatus?>(TicketStatus.Resolved)), "Tester", CancellationToken.None)).Value;

        var result = (await _env.Tickets.UpdateAsync(
            ticket.Id,
            Patch(resolved.Version, status: Set<TicketStatus?>(TicketStatus.Open), priority: Set<TicketPriority?>(TicketPriority.High)),
            "Tester",
            CancellationToken.None)).Value;

        Assert.Equal(ticket.CreatedAt.AddHours(8), result.DueAt);
        Assert.Null(result.ResolvedAt);
    }

    [Fact]
    public async Task A_demoted_ticket_is_not_at_risk_while_most_of_its_window_is_left()
    {
        // High 8h window, demoted to Low: the deadline stays at 8h, so at 1h it is on track and at 7h it is at risk.
        var ticket = await _env.CreateAsync(priority: TicketPriority.High);
        await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, priority: Set<TicketPriority?>(TicketPriority.Low)), "Tester", CancellationToken.None);

        _env.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(SlaState.OnTrack, (await _env.Tickets.GetAsync(ticket.Id, CancellationToken.None)).Value.SlaState);

        _env.Clock.Advance(TimeSpan.FromHours(6));
        Assert.Equal(SlaState.AtRisk, (await _env.Tickets.GetAsync(ticket.Id, CancellationToken.None)).Value.SlaState);
    }

    [Fact]
    public async Task A_ticket_raised_from_low_is_judged_against_its_new_window()
    {
        var ticket = await _env.CreateAsync(priority: TicketPriority.Low);
        await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, priority: Set<TicketPriority?>(TicketPriority.High)), "Tester", CancellationToken.None);

        _env.Clock.Advance(TimeSpan.FromHours(7));

        Assert.Equal(SlaState.AtRisk, (await _env.Tickets.GetAsync(ticket.Id, CancellationToken.None)).Value.SlaState);
    }

    [Fact]
    public async Task Customer_name_is_kept_when_absent_and_cleared_by_null_when_an_email_remains()
    {
        var ticket = await _env.CreateAsync(customerName: "Priya Nair", customerEmail: "priya@example.com");

        var unchanged = (await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, title: Text("Another title")), "Tester", CancellationToken.None)).Value;
        Assert.Equal("Priya Nair", unchanged.CustomerName);

        var cleared = (await _env.Tickets.UpdateAsync(ticket.Id, Patch(2, customerName: Text(null)), "Tester", CancellationToken.None)).Value;
        Assert.Null(cleared.CustomerName);
        Assert.Equal("priya@example.com", cleared.CustomerEmail);
        Assert.Contains(cleared.History, e => e.Field == "customerName" && e.From == "Priya Nair" && e.To is null);
    }

    [Fact]
    public async Task Customer_email_can_be_cleared_when_a_name_remains()
    {
        var ticket = await _env.CreateAsync(customerName: "Priya Nair", customerEmail: "priya@example.com");

        var cleared = (await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, customerEmail: Text(null)), "Tester", CancellationToken.None)).Value;

        Assert.Null(cleared.CustomerEmail);
        Assert.Equal("Priya Nair", cleared.CustomerName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_blank_customer_name_or_email_is_rejected_rather_than_cleared(string blank)
    {
        var ticket = await _env.CreateAsync(customerName: "Priya Nair", customerEmail: "priya@example.com");

        var name = await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, customerName: Text(blank)), "Tester", CancellationToken.None);
        var email = await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, customerEmail: Text(blank)), "Tester", CancellationToken.None);

        Assert.Equal(ErrorCodes.ValidationFailed, name.Error.Code);
        Assert.Contains("customerName", name.Error.Details!.Keys);
        Assert.Equal(ErrorCodes.ValidationFailed, email.Error.Code);
        Assert.Contains("customerEmail", email.Error.Details!.Keys);
    }

    [Fact]
    public async Task Clearing_both_contact_fields_is_rejected_on_both_keys_and_changes_nothing()
    {
        var ticket = await _env.CreateAsync(customerName: "Priya Nair", customerEmail: "priya@example.com");

        var result = await _env.Tickets.UpdateAsync(
            ticket.Id,
            Patch(1, title: Text("A new title"), customerName: Text(null), customerEmail: Text(null)),
            "Tester",
            CancellationToken.None);

        Assert.Equal(ErrorCodes.ValidationFailed, result.Error.Code);
        Assert.Contains("customerName", result.Error.Details!.Keys);
        Assert.Contains("customerEmail", result.Error.Details!.Keys);

        var stored = (await _env.Tickets.GetAsync(ticket.Id, CancellationToken.None)).Value;
        Assert.Equal(1, stored.Version);
        Assert.Equal("Cannot export report", stored.Title);
        Assert.Single(stored.History);
    }

    [Fact]
    public async Task Clearing_the_only_contact_field_is_rejected()
    {
        var ticket = await _env.CreateAsync(customerName: "Priya Nair", customerEmail: null);

        var result = await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, customerName: Text(null)), "Tester", CancellationToken.None);

        Assert.Equal(ErrorCodes.ValidationFailed, result.Error.Code);
        Assert.Contains("customerName", result.Error.Details!.Keys);
        Assert.Contains("customerEmail", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task Clearing_one_field_while_setting_the_other_in_the_same_request_is_allowed()
    {
        var ticket = await _env.CreateAsync(customerName: "Priya Nair", customerEmail: null);

        var result = await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, customerName: Text(null), customerEmail: Text("priya@example.com")), "Tester", CancellationToken.None);

        Assert.Null(result.Value.CustomerName);
        Assert.Equal("priya@example.com", result.Value.CustomerEmail);
    }

    [Fact]
    public async Task Resolutions_in_the_trend_come_from_history_so_a_reopened_ticket_still_counts()
    {
        var ticket = await _env.CreateAsync();
        var resolved = (await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(1, status: Set<TicketStatus?>(TicketStatus.Resolved)), "Tester", CancellationToken.None)).Value;
        _env.Clock.Advance(TimeSpan.FromDays(1));
        await _env.Tickets.UpdateAsync(
            ticket.Id, Patch(resolved.Version, status: Set<TicketStatus?>(TicketStatus.Open)), "Tester", CancellationToken.None);

        var trend = (await _env.Tickets.GetOverviewAsync(CancellationToken.None)).Trend;

        Assert.Equal(1, trend[^2].Resolved);
        Assert.Equal(0, trend[^1].Resolved);
        Assert.Equal(1, trend[^2].Created);
    }

    [Fact]
    public async Task Bulk_update_returns_comment_counts_for_every_ticket()
    {
        var first = await _env.CreateAsync("First ticket");
        await _env.Comments.AddAsync(first.Id, new("Looking into it"), "Chloe Martin", CancellationToken.None);

        var result = await _env.Tickets.BulkUpdateAsync(
            new BulkUpdateRequest([new(first.Id, 1)], Set<TicketStatus?>(TicketStatus.InProgress), default, default),
            "Tester",
            CancellationToken.None);

        Assert.Equal(1, Assert.Single(result.Value.Updated).CommentCount);
    }

    [Fact]
    public async Task The_list_returns_summary_fields_with_the_comment_count()
    {
        var ticket = await _env.CreateAsync(priority: TicketPriority.High);
        await _env.Comments.AddAsync(ticket.Id, new("One"), "Chloe Martin", CancellationToken.None);
        await _env.Comments.AddAsync(ticket.Id, new("Two"), "Chloe Martin", CancellationToken.None);

        var page = (await _env.Tickets.ListAsync(new TicketQuery(), CancellationToken.None)).Value;

        var item = Assert.Single(page.Items);
        Assert.Equal(2, item.CommentCount);
        Assert.Equal(ticket.DueAt, item.DueAt);
        Assert.Equal(SlaState.OnTrack, item.SlaState);
    }
}
