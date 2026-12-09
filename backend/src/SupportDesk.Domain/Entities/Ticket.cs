using SupportDesk.Domain.Enums;
using SupportDesk.Domain.Sla;

namespace SupportDesk.Domain.Entities;

public sealed class Ticket
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public required string Description { get; set; }

    public string? CustomerName { get; set; }

    public string? CustomerEmail { get; set; }

    public TicketStatus Status { get; private set; }

    public TicketPriority Priority { get; private set; }

    public TicketCategory Category { get; set; }

    public string? Assignee { get; set; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? ResolvedAt { get; private set; }

    public DateTime DueAt { get; private set; }

    // From this moment on the ticket counts as at risk. Stored so SLA filters can compare it in SQL;
    // it is always SlaPolicy.AtRiskFrom(CreatedAt, DueAt).
    public DateTime AtRiskFrom { get; private set; }

    public int Version { get; private set; } = 1;

    public List<Comment> Comments { get; } = [];

    public List<TicketEvent> Events { get; } = [];

    public bool IsTerminal => Status is TicketStatus.Resolved or TicketStatus.Closed;

    public SlaState GetSlaState(DateTime now) => SlaPolicy.Evaluate(CreatedAt, DueAt, ResolvedAt, now);

    // On an active ticket a priority change can bring the deadline forward but never push it back, so
    // demoting a ticket cannot erase an SLA that was already running. Once the ticket is Resolved or Closed the
    // deadline is frozen, so a met SLA cannot turn into a breached one by editing the priority afterwards.
    // The rule looks at the status at the time of the call: callers that change both apply the status first.
    public void SetPriority(TicketPriority priority)
    {
        Priority = priority;
        if (!IsTerminal)
        {
            ApplyPriorityDeadline();
        }
    }

    // Moving between Resolved and Closed keeps the original resolution time; reopening clears it and applies a
    // priority that was raised while the ticket was frozen, so a reopened High ticket runs on the High target.
    public void SetStatus(TicketStatus status, DateTime now)
    {
        Status = status;
        ResolvedAt = IsTerminal ? ResolvedAt ?? now : null;
        if (!IsTerminal)
        {
            ApplyPriorityDeadline();
        }
    }

    private void ApplyPriorityDeadline()
    {
        var due = SlaPolicy.DueAt(CreatedAt, Priority);
        if (due < DueAt)
        {
            DueAt = due;
            AtRiskFrom = SlaPolicy.AtRiskFrom(CreatedAt, due);
        }
    }

    public void MarkChanged(DateTime now)
    {
        UpdatedAt = now;
        Version++;
    }

    public static Ticket Create(string title, string description, TicketPriority priority, DateTime now)
    {
        var due = SlaPolicy.DueAt(now, priority);

        return new Ticket
        {
            Title = title,
            Description = description,
            CreatedAt = now,
            UpdatedAt = now,
            Status = TicketStatus.Open,
            Priority = priority,
            DueAt = due,
            AtRiskFrom = SlaPolicy.AtRiskFrom(now, due),
        };
    }
}
