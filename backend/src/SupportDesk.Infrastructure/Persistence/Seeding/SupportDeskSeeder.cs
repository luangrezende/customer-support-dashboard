using SupportDesk.Application.Common;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;
using SupportDesk.Domain.Sla;

namespace SupportDesk.Infrastructure.Persistence.Seeding;

// Builds demo data relative to the current time, so SLA states and the trend look like an ordinary working week on
// every start: a few late and at-risk tickets, a backlog that is mostly on track, and steady daily arrivals and
// resolutions. Tickets are created through the same domain operations the services use, so history and versions
// line up. The result depends only on the clock, never on randomness.
internal sealed class SupportDeskSeeder(SupportDeskDbContext db, TimeProvider clock)
{
    public const string MarkerName = "demo-tickets-v1";
    public const int FirstTicketId = 1001;

    // Finished tickets created in the trend window are spread over yesterday and the five days before it;
    // today's arrivals come from the open tickets alone.
    private const int RecentFirstDay = 1;
    private const int RecentLastDay = 6;

    private static readonly TimeSpan MinTodayHistory = TimeSpan.FromHours(3);

    // Fractions of the SLA target after which finished tickets get resolved; the last one resolves late.
    private static readonly double[] ResolutionShares = [0.3, 0.5, 0.7, 0.85, 0.4, 0.95, 0.6, 1.15];

    // Low-priority tickets have three days to resolve; the ones created earlier in the week are resolved late in that
    // window, which keeps resolutions coming in on the most recent days too.
    private static readonly double[] LowPriorityShares = [0.88, 0.95, 0.92];

    // Carry-over tickets stay inside their target but are resolved well after they arrived.
    private static readonly double[] CarryoverShares = [0.65, 0.8, 0.95, 0.7, 0.85, 0.9, 0.75, 0.6];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var tickets = BuildAll(now);

        for (var index = 0; index < tickets.Count; index++)
        {
            tickets[index].Id = FirstTicketId + index;
            db.Tickets.Add(tickets[index]);
        }

        db.SeedMarkers.Add(new SeedMarker { Name = MarkerName, AppliedAt = now });
        await db.SaveChangesAsync(cancellationToken);
    }

    // Oldest first, which is also the order of the ticket ids.
    internal static List<Ticket> BuildAll(DateTime now)
    {
        var scenarios = SeedCatalog.Scenarios;
        var today = now.Date;
        var tickets = new List<(DateTime CreatedAt, Ticket Ticket)>();

        var arrivalsPerDay = new int[RecentLastDay + 1];
        foreach (var (index, plan) in SeedCatalog.Active)
        {
            var scenario = scenarios[index];
            var createdAt = now - (SlaPolicy.TargetFor(scenario.Priority) * plan.Share);
            var day = (today - createdAt.Date).Days;
            if (day <= RecentLastDay)
            {
                arrivalsPerDay[day]++;
            }

            var status = plan.Assignee is not null && plan.Started ? TicketStatus.InProgress : TicketStatus.Open;
            tickets.Add((createdAt, Build(scenario, index, createdAt, plan.Assignee, status, null, now)));
        }

        var finished = Enumerable.Range(0, scenarios.Count).Where(index => !SeedCatalog.Active.ContainsKey(index)).ToList();
        var carryover = finished.Where(SeedCatalog.Carryover.Contains).ToList();
        var recent = finished.Except(carryover).ToList();

        for (var position = 0; position < carryover.Count; position++)
        {
            var index = carryover[position];
            var createdAt = today.AddDays(position % 2 == 0 ? -7 : -8) + TimeOfDay(position);
            var resolvedAt = createdAt + (SlaPolicy.TargetFor(scenarios[index].Priority) * CarryoverShares[position % CarryoverShares.Length]);
            var status = position % 2 == 0 ? TicketStatus.Closed : TicketStatus.Resolved;
            tickets.Add((createdAt, Build(scenarios[index], index, createdAt, Agent(position), status, resolvedAt, now)));
        }

        // The first few finished tickets are fixed to the latest days, so there are resolutions yesterday and today
        // as well as earlier in the week; today's only once enough of the day has passed to have a believable history.
        var todayHistory = now - today >= MinTodayHistory;
        for (var position = 0; position < recent.Count; position++)
        {
            var index = recent[position];
            DateTime createdAt;
            if (position <= 2)
            {
                var day = position == 0 ? 1 : 2;
                arrivalsPerDay[day]++;
                createdAt = today.AddDays(-day) + TimeOfDay(position);
            }
            else if (position <= 4 && todayHistory)
            {
                createdAt = today + ((now - today) * (position == 3 ? 0.15 : 0.4));
            }
            else
            {
                var day = QuietestDay(arrivalsPerDay);
                arrivalsPerDay[day]++;
                createdAt = today.AddDays(-day) + TimeOfDay(position + carryover.Count);
            }

            var share = scenarios[index].Priority == TicketPriority.Low
                ? LowPriorityShares[position % LowPriorityShares.Length]
                : ResolutionShares[position % ResolutionShares.Length];
            var resolvedAt = createdAt + (SlaPolicy.TargetFor(scenarios[index].Priority) * share);
            var status = position % 3 == 0 ? TicketStatus.Closed : TicketStatus.Resolved;
            tickets.Add((createdAt, Build(scenarios[index], index, createdAt, Agent(position + carryover.Count), status, resolvedAt, now)));
        }

        return tickets.OrderBy(entry => entry.CreatedAt).Select(entry => entry.Ticket).ToList();
    }

    // Water-filling: each ticket lands on the quietest day, so arrivals stay level whatever the time of day.
    private static int QuietestDay(int[] arrivalsPerDay) =>
        Enumerable.Range(RecentFirstDay, RecentLastDay - RecentFirstDay + 1)
            .OrderBy(candidate => arrivalsPerDay[candidate])
            .ThenByDescending(candidate => candidate)
            .First();

    // Working hours, 08:00 to 18:00, in a fixed pseudo-random order.
    private static TimeSpan TimeOfDay(int position) => TimeSpan.FromHours(8 + (((position * 37) + 11) % 100) / 10.0);

    private static string Agent(int position) => SeedCatalog.Team[position % SeedCatalog.Team.Count];

    private static Ticket Build(
        SeedScenario scenario, int index, DateTime createdAt, string? assignee, TicketStatus finalStatus, DateTime? resolvedAt, DateTime now)
    {
        var customer = SeedCatalog.Customers[scenario.Customer];
        var actor = assignee ?? ActorName.Default;

        var ticket = Ticket.Create(scenario.Title, scenario.Description, scenario.Priority, createdAt);
        ticket.CustomerName = customer.Name;
        ticket.CustomerEmail = customer.Email;
        ticket.Category = scenario.Category;
        ticket.Assignee = assignee;
        ticket.Events.Add(Event(createdAt, ActorName.Default, TicketEventKind.Created));

        var cursor = createdAt;

        if (assignee is not null)
        {
            cursor += TimeSpan.FromMinutes(15);
            Change(ticket, cursor, ActorName.Default, "assignee", null, assignee);
        }

        if (scenario.Priority == TicketPriority.High && index % 7 == 3)
        {
            cursor += TimeSpan.FromMinutes(10);
            Change(ticket, cursor, ActorName.Default, "priority", nameof(TicketPriority.Medium), nameof(TicketPriority.High));
        }

        if (finalStatus != TicketStatus.Open)
        {
            cursor += TimeSpan.FromMinutes(20);
            Change(ticket, cursor, actor, "status", nameof(TicketStatus.Open), nameof(TicketStatus.InProgress));
            ticket.SetStatus(TicketStatus.InProgress, cursor);
        }

        DateTime? resolved = null;
        if (finalStatus is TicketStatus.Resolved or TicketStatus.Closed)
        {
            // The resolution event is what the trend counts, so it always exists and always lies in the past.
            var earliest = cursor + TimeSpan.FromMinutes(10);
            var latest = now - TimeSpan.FromMinutes(5);
            resolved = new DateTime(Math.Min(Math.Max(resolvedAt!.Value.Ticks, earliest.Ticks), latest.Ticks), DateTimeKind.Utc);

            Change(ticket, resolved.Value, actor, "status", nameof(TicketStatus.InProgress), nameof(TicketStatus.Resolved));
            ticket.SetStatus(TicketStatus.Resolved, resolved.Value);
        }

        if (finalStatus == TicketStatus.Closed)
        {
            var closedAt = resolved!.Value + TimeSpan.FromTicks(Math.Min(TimeSpan.FromHours(24).Ticks, (now - resolved.Value).Ticks / 2));
            Change(ticket, closedAt, actor, "status", nameof(TicketStatus.Resolved), nameof(TicketStatus.Closed));
            ticket.SetStatus(TicketStatus.Closed, closedAt);
        }

        AddComments(ticket, customer, assignee, index, now - createdAt, createdAt + TimeSpan.FromMinutes(30), resolved ?? now);

        return ticket;
    }

    private static void AddComments(
        Ticket ticket, SeedCustomer customer, string? assignee, int index, TimeSpan age, DateTime from, DateTime until)
    {
        var count = (index * 5 + 2) % 6;
        if (assignee is null)
        {
            count = Math.Min(count, 2);
        }

        if (age < TimeSpan.FromHours(3))
        {
            count = Math.Min(count, 1);
        }

        var customerAuthor = customer.Name ?? customer.Email!;
        var agentReplies = SeedCatalog.AgentReplies[ticket.Category];
        var resolved = ticket.Status is TicketStatus.Resolved or TicketStatus.Closed;

        for (var k = 0; k < count; k++)
        {
            var at = from + (until - from) * (k + 1) / (count + 1);
            var byAgent = assignee is not null && k % 2 == 0;
            var author = byAgent ? assignee! : customerAuthor;
            // Agent and customer take turns, so turn n is the agent's n-th message and the customer's answer to it.
            var turn = k / 2;
            var body = (byAgent, assignee) switch
            {
                (true, _) => agentReplies[Math.Min(turn, agentReplies.Length - 1)],
                (false, null) => SeedCatalog.CustomerFollowUps[(index + k) % SeedCatalog.CustomerFollowUps.Count],
                _ when resolved && k == count - 1 => SeedCatalog.CustomerConfirmsFix,
                _ when turn == 0 => SeedCatalog.CustomerFirstAnswers[index % SeedCatalog.CustomerFirstAnswers.Count],
                _ => SeedCatalog.CustomerLaterAnswers[index % SeedCatalog.CustomerLaterAnswers.Count],
            };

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
