using Microsoft.EntityFrameworkCore;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;
using SupportDesk.Domain.Sla;
using SupportDesk.Tests.Support;

namespace SupportDesk.Tests.Application;

// The SLA filters, the overview and "attention" run as SQL; this checks the translated query against
// the in-memory evaluation on a real SQLite database, including tickets whose priority changed.
public sealed class SlaQueryTests : IDisposable
{
    private static readonly DateTime Created = new(2026, 12, 8, 8, 0, 0, DateTimeKind.Utc);

    private readonly TestEnvironment _env = new();

    public void Dispose() => _env.Dispose();

    [Fact]
    public async Task The_database_filters_agree_with_the_in_memory_evaluation()
    {
        var tickets = new List<Ticket>();
        foreach (var from in Enum.GetValues<TicketPriority>())
        {
            foreach (var to in Enum.GetValues<TicketPriority>())
            {
                foreach (var resolveAfterHours in new double?[] { null, 2, 40, 90 })
                {
                    var ticket = Ticket.Create($"{from} to {to}, resolved {resolveAfterHours}", "Description", from, Created);
                    ticket.Assignee = (int)from % 2 == 0 ? null : "Ana Souza";
                    if (resolveAfterHours is { } hours)
                    {
                        ticket.SetStatus(TicketStatus.Resolved, Created.AddHours(hours));
                    }

                    ticket.SetPriority(to);
                    tickets.Add(ticket);
                }
            }
        }

        _env.Db.Tickets.AddRange(tickets);
        await _env.Db.SaveChangesAsync();

        foreach (var offset in new double[] { 0, 1, 5.99, 6, 6.01, 8, 8.01, 17.99, 18, 24, 24.01, 53.99, 54, 72, 100 })
        {
            var now = Created.AddHours(offset);

            foreach (var state in Enum.GetValues<SlaState>())
            {
                var inDatabase = await _env.Db.Tickets.Where(SlaPolicy.Matching([state], now)).Select(t => t.Id).OrderBy(id => id).ToListAsync();
                var inMemory = tickets.Where(t => t.GetSlaState(now) == state).Select(t => t.Id).Order().ToList();

                Assert.True(inMemory.SequenceEqual(inDatabase), $"{state} at +{offset}h");
            }

            var attentionInDatabase = await _env.Db.Tickets.Where(SlaPolicy.NeedsAttention(now)).Select(t => t.Id).OrderBy(id => id).ToListAsync();
            var attentionInMemory = tickets
                .Where(t => t.ResolvedAt is null && (t.GetSlaState(now) is SlaState.AtRisk or SlaState.Breached || (t.Priority == TicketPriority.High && t.Assignee is null)))
                .Select(t => t.Id)
                .Order()
                .ToList();

            Assert.True(attentionInMemory.SequenceEqual(attentionInDatabase), $"attention at +{offset}h");
        }
    }
}
