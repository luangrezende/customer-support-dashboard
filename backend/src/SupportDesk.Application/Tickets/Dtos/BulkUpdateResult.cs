namespace SupportDesk.Application.Tickets.Dtos;

public sealed record BulkUpdateResult(IReadOnlyList<TicketSummary> Updated);
