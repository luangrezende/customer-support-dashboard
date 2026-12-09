using SupportDesk.Application.Common;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;
using SupportDesk.Domain.Sla;

namespace SupportDesk.Infrastructure.Persistence.Seeding;

// Builds demo data relative to the current time so SLA states and the "today" counters look alive on every start.
// Tickets are created through the same domain operations the services use, so history and versions line up.
internal sealed class SupportDeskSeeder(SupportDeskDbContext db, TimeProvider clock)
{
    public const string MarkerName = "demo-tickets-v1";
    public const int FirstTicketId = 1001;

    // Fractions of the SLA target after which seeded tickets get resolved; values above 1 produce breached ones.
    private static readonly double[] ResolutionShares = [0.35, 0.6, 0.9, 1.3, 0.5, 0.8, 1.1, 0.25];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var scenarios = SeedCatalog.Scenarios.OrderByDescending(s => s.AgeHours).ToList();

        for (var index = 0; index < scenarios.Count; index++)
        {
            db.Tickets.Add(Build(FirstTicketId + index, index, scenarios[index], now));
        }

        db.SeedMarkers.Add(new SeedMarker { Name = MarkerName, AppliedAt = now });
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Ticket Build(int id, int index, SeedScenario scenario, DateTime now)
    {
        var customer = SeedCatalog.Customers[scenario.Customer];
        var createdAt = now - TimeSpan.FromHours(scenario.AgeHours);
        var actor = scenario.Assignee ?? ActorName.Default;

        var ticket = Ticket.Create(scenario.Title, scenario.Description, scenario.Priority, createdAt);
        ticket.Id = id;
        ticket.CustomerName = customer.Name;
        ticket.CustomerEmail = customer.Email;
        ticket.Category = scenario.Category;
        ticket.Assignee = scenario.Assignee;
        ticket.Events.Add(Event(createdAt, ActorName.Default, TicketEventKind.Created));

        var cursor = createdAt;

        if (scenario.Assignee is not null)
        {
            cursor += TimeSpan.FromMinutes(15);
            Change(ticket, cursor, ActorName.Default, "assignee", null, scenario.Assignee);
        }

        if (scenario.Priority == TicketPriority.High && index % 7 == 3)
        {
            cursor += TimeSpan.FromMinutes(10);
            Change(ticket, cursor, ActorName.Default, "priority", nameof(TicketPriority.Medium), nameof(TicketPriority.High));
        }

        DateTime? resolvedAt = null;
        if (scenario.Status != TicketStatus.Open)
        {
            cursor += TimeSpan.FromMinutes(20);
            Change(ticket, cursor, actor, "status", nameof(TicketStatus.Open), nameof(TicketStatus.InProgress));
            ticket.SetStatus(TicketStatus.InProgress, cursor);
        }

        if (scenario.Status is TicketStatus.Resolved or TicketStatus.Closed)
        {
            var target = SlaPolicy.TargetFor(scenario.Priority) * ResolutionShares[index % ResolutionShares.Length];
            var earliest = cursor + TimeSpan.FromMinutes(10);
            var latest = now - TimeSpan.FromMinutes(5);
            resolvedAt = new DateTime(Math.Min(Math.Max((createdAt + target).Ticks, earliest.Ticks), latest.Ticks), DateTimeKind.Utc);

            Change(ticket, resolvedAt.Value, actor, "status", nameof(TicketStatus.InProgress), nameof(TicketStatus.Resolved));
            ticket.SetStatus(TicketStatus.Resolved, resolvedAt.Value);
        }

        if (scenario.Status == TicketStatus.Closed)
        {
            var closedAt = resolvedAt!.Value + TimeSpan.FromTicks(Math.Min(TimeSpan.FromHours(24).Ticks, (now - resolvedAt.Value).Ticks / 2));
            Change(ticket, closedAt, actor, "status", nameof(TicketStatus.Resolved), nameof(TicketStatus.Closed));
            ticket.SetStatus(TicketStatus.Closed, closedAt);
        }

        AddComments(ticket, customer, scenario, index, createdAt + TimeSpan.FromMinutes(30), resolvedAt ?? now);

        return ticket;
    }

    private static void AddComments(
        Ticket ticket, SeedCustomer customer, SeedScenario scenario, int index, DateTime from, DateTime until)
    {
        var count = (index * 5 + 2) % 6;
        if (scenario.Assignee is null)
        {
            count = Math.Min(count, 2);
        }

        if (scenario.AgeHours < 3)
        {
            count = Math.Min(count, 1);
        }

        var customerAuthor = customer.Name ?? customer.Email!;
        var agentReplies = SeedCatalog.AgentReplies[scenario.Category];

        for (var k = 0; k < count; k++)
        {
            var at = from + (until - from) * (k + 1) / (count + 1);
            var byAgent = scenario.Assignee is not null && k % 2 == 0;
            var author = byAgent ? scenario.Assignee! : customerAuthor;
            var body = byAgent
                ? agentReplies[(index + k) % agentReplies.Length]
                : SeedCatalog.CustomerReplies[(index + k) % SeedCatalog.CustomerReplies.Count];

            ticket.Comments.Add(new Comment { Author = author, Body = body, CreatedAt = at });
            ticket.Events.Add(Event(at, author, TicketEventKind.Commented));
        }
    }

    private static void Change(Ticket ticket, DateTime at, string actor, string field, string? from, string? to)
    {
        ticket.Events.Add(Event(at, actor, TicketEventKind.Updated, field, from, to));
        ticket.MarkChanged(at);
    }

    private static TicketEvent Event(
        DateTime at, string actor, TicketEventKind kind, string? field = null, string? from = null, string? to = null) =>
        new() { At = at, Actor = actor, Kind = kind, Field = field, From = from, To = to };
}
