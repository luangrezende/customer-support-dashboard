using System.Linq.Expressions;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Domain.Sla;

public static class SlaPolicy
{
    // A ticket is at risk once the time left is at most this share of its target window.
    private const double AtRiskShare = 0.25;

    public static TimeSpan TargetFor(TicketPriority priority) => priority switch
    {
        TicketPriority.High => TimeSpan.FromHours(8),
        TicketPriority.Medium => TimeSpan.FromHours(24),
        TicketPriority.Low => TimeSpan.FromHours(72),
        _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, null),
    };

    public static DateTime DueAt(DateTime createdAt, TicketPriority priority) => createdAt + TargetFor(priority);

    public static SlaState Evaluate(TicketPriority priority, DateTime dueAt, DateTime? resolvedAt, DateTime now)
    {
        if (resolvedAt is { } resolved)
        {
            return resolved <= dueAt ? SlaState.Met : SlaState.Breached;
        }

        if (now > dueAt)
        {
            return SlaState.Breached;
        }

        return dueAt - now <= AtRiskWindow(priority) ? SlaState.AtRisk : SlaState.OnTrack;
    }

    // Query form of Evaluate so SLA filters run in the database. SlaPolicyTests keeps the two in agreement.
    public static Expression<Func<Ticket, bool>> Matching(IReadOnlyCollection<SlaState> states, DateTime now)
    {
        var wantsOnTrack = states.Contains(SlaState.OnTrack);
        var wantsAtRisk = states.Contains(SlaState.AtRisk);
        var wantsBreached = states.Contains(SlaState.Breached);
        var wantsMet = states.Contains(SlaState.Met);

        var highRiskStart = now + AtRiskWindow(TicketPriority.High);
        var mediumRiskStart = now + AtRiskWindow(TicketPriority.Medium);
        var lowRiskStart = now + AtRiskWindow(TicketPriority.Low);

        return t =>
            (wantsMet && t.ResolvedAt != null && t.ResolvedAt <= t.DueAt)
            || (wantsBreached && (t.ResolvedAt != null ? t.ResolvedAt > t.DueAt : t.DueAt < now))
            || (wantsAtRisk && t.ResolvedAt == null && t.DueAt >= now
                && t.DueAt <= (t.Priority == TicketPriority.High ? highRiskStart
                    : t.Priority == TicketPriority.Medium ? mediumRiskStart : lowRiskStart))
            || (wantsOnTrack && t.ResolvedAt == null && t.DueAt >= now
                && t.DueAt > (t.Priority == TicketPriority.High ? highRiskStart
                    : t.Priority == TicketPriority.Medium ? mediumRiskStart : lowRiskStart));
    }

    // Active tickets that are already late, about to be late, or high priority with nobody on them.
    public static Expression<Func<Ticket, bool>> NeedsAttention(DateTime now)
    {
        var highRiskStart = now + AtRiskWindow(TicketPriority.High);
        var mediumRiskStart = now + AtRiskWindow(TicketPriority.Medium);
        var lowRiskStart = now + AtRiskWindow(TicketPriority.Low);

        return t =>
            t.ResolvedAt == null
            && (t.DueAt <= (t.Priority == TicketPriority.High ? highRiskStart
                    : t.Priority == TicketPriority.Medium ? mediumRiskStart : lowRiskStart)
                || (t.Priority == TicketPriority.High && t.Assignee == null));
    }

    private static TimeSpan AtRiskWindow(TicketPriority priority) => TargetFor(priority) * AtRiskShare;
}
