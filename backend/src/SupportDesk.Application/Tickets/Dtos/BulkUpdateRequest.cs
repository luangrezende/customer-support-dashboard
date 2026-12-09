using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

public sealed record BulkUpdateRequest(
    IReadOnlyList<int> Ids,
    TicketStatus? Status,
    TicketPriority? Priority,
    string? Assignee);
