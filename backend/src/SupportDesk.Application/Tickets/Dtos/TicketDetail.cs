using SupportDesk.Application.Comments;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

public sealed record TicketDetail(
    int Id,
    string Title,
    string Description,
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
    int CommentCount,
    IReadOnlyList<CommentView> Comments,
    IReadOnlyList<TicketEventView> History);
