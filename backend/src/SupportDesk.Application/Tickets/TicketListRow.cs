using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets;

// What a list page needs from a ticket. Projecting to this keeps the description and other long text out of the query.
public sealed record TicketListRow(
    int Id,
    string Title,
    string? CustomerName,
    string? CustomerEmail,
    TicketStatus Status,
    TicketPriority Priority,
    TicketCategory Category,
    string? Assignee,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ResolvedAt,
    DateTime DueAt,
    int Version,
    int CommentCount);
