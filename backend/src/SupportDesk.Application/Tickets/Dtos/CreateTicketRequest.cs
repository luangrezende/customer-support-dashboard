using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

public sealed record CreateTicketRequest(
    string Title,
    string Description,
    string? CustomerName,
    string? CustomerEmail,
    TicketPriority? Priority,
    TicketCategory? Category,
    string? Assignee);
