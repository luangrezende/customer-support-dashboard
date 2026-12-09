using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

// A null member means "leave unchanged"; an empty string clears an optional text field or the assignee.
public sealed record UpdateTicketRequest(
    int? Version,
    string? Title,
    string? Description,
    string? CustomerName,
    string? CustomerEmail,
    TicketStatus? Status,
    TicketPriority? Priority,
    TicketCategory? Category,
    string? Assignee);
