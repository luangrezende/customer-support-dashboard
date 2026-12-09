namespace SupportDesk.Application.Tickets;

public sealed record TicketSearchResult(IReadOnlyList<TicketListRow> Rows, int Total);
