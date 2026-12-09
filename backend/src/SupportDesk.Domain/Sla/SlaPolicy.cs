using System.Linq.Expressions;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Domain.Sla;

public static class SlaPolicy
{
    // A ticket is at risk once the time left is at most a quarter of its own window (DueAt - CreatedAt).
    // The window is the one the ticket actually runs on: a demoted ticket keeps the tighter deadline it already had.
    private const int AtRiskDivisor = 4;

    public static TimeSpan TargetFor(TicketPriority priority) => priority switch
    {
        TicketPriority.High => TimeSpan.FromHours(8),
        TicketPriority.Medium => TimeSpan.FromHours(24),
        TicketPriority.Low => TimeSpan.FromHours(72),
        _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, null),
    };

    public static DateTime DueAt(DateTime createdAt, TicketPriority priority) => createdAt + TargetFor(priority);

    public static DateTime AtRiskFrom(DateTime createdAt, DateTime dueAt) =>
        dueAt - TimeSpan.FromTicks((dueAt - createdAt).Ticks / AtRiskDivisor);

    public static SlaState Evaluate(DateTime createdAt, DateTime dueAt, DateTime? resolvedAt, DateTime now)
    {
        if (resolvedAt is { } resolved)
        {
            return resolved <= dueAt ? SlaState.Met : SlaState.Breached;
        }

        if (now > dueAt)
        {
            return SlaState.Breached;
        }

        return now >= AtRiskFrom(createdAt, dueAt) ? SlaState.AtRisk : SlaState.OnTrack;
    }

    // Query form of Evaluate so SLA filters run in the database. SlaPolicyTests keeps the two in agreement.
    public static Expression<Func<Ticket, bool>> Matching(IReadOnlyCollection<SlaState> states, DateTime now)
    {
        var wantsOnTrack = states.Contains(SlaState.OnTrack);
        var wantsAtRisk = states.Contains(SlaState.AtRisk);
        var wantsBreached = states.Contains(SlaState.Breached);
        var wantsMet = states.Contains(SlaState.Met);

        return t =>
            (wantsMet && t.ResolvedAt != null && t.ResolvedAt <= t.DueAt)
            || (wantsBreached && (t.ResolvedAt != null ? t.ResolvedAt > t.DueAt : t.DueAt < now))
            || (wantsAtRisk && t.ResolvedAt == null && t.DueAt >= now && t.AtRiskFrom <= now)
            || (wantsOnTrack && t.ResolvedAt == null && t.DueAt >= now && t.AtRiskFrom > now);
    }

    // Active tickets that are already late, about to be late, or high priority with nobody on them.
    public static Expression<Func<Ticket, bool>> NeedsAttention(DateTime now) =>
        t => t.ResolvedAt == null
            && (t.AtRiskFrom <= now || (t.Priority == TicketPriority.High && t.Assignee == null));
}
