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
    public async Task Customer_name_cannot_be_cleared()
    {
        var ticket = await _env.CreateAsync();

        var result = await _env.Tickets.UpdateAsync(ticket.Id, Patch(1, customerName: Text(null)), "Tester", CancellationToken.None);

        Assert.Equal(ErrorCodes.ValidationFailed, result.Error.Code);
        Assert.Contains("customerName", result.Error.Details!.Keys);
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
}
