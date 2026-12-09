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

    public int Version { get; private set; } = 1;

    public List<Comment> Comments { get; } = [];

    public List<TicketEvent> Events { get; } = [];

    public SlaState GetSlaState(DateTime now) => SlaPolicy.Evaluate(Priority, DueAt, ResolvedAt, now);

    // A priority change can bring the deadline forward but never push it back, so demoting a ticket
    // cannot erase an SLA that was already running.
    public void SetPriority(TicketPriority priority)
    {
        Priority = priority;
        var due = SlaPolicy.DueAt(CreatedAt, priority);
        if (due < DueAt)
        {
            DueAt = due;
        }
    }

    // Moving between Resolved and Closed keeps the original resolution time; reopening clears it.
    public void SetStatus(TicketStatus status, DateTime now)
    {
        Status = status;
        ResolvedAt = status is TicketStatus.Resolved or TicketStatus.Closed ? ResolvedAt ?? now : null;
    }

    public void MarkChanged(DateTime now)
    {
        UpdatedAt = now;
        Version++;
    }

    public static Ticket Create(string title, string description, TicketPriority priority, DateTime now) =>
        new()
        {
            Title = title,
            Description = description,
            CreatedAt = now,
            UpdatedAt = now,
            Status = TicketStatus.Open,
            Priority = priority,
            DueAt = SlaPolicy.DueAt(now, priority),
        };
}
