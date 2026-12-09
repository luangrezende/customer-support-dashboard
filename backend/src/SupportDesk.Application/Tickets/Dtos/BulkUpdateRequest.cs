using SupportDesk.Application.Common;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

public sealed record BulkUpdateRequest(
    IReadOnlyList<BulkItem> Items,
    Optional<TicketStatus?> Status,
    Optional<TicketPriority?> Priority,
    Optional<string?> Assignee);
