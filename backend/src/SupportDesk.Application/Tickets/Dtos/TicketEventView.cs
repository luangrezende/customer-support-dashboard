using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

public sealed record TicketEventView(
    int Id,
    int TicketId,
    DateTime At,
    string Actor,
    TicketEventKind Kind,
    string? Field,
    string? From,
    string? To);
