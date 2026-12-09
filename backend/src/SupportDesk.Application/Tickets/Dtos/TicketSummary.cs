using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

public sealed record TicketSummary(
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
    SlaState SlaState,
    int Version,
    int CommentCount);
