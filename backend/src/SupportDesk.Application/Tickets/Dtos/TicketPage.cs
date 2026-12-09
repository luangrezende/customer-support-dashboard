namespace SupportDesk.Application.Tickets.Dtos;

public sealed record TicketPage(IReadOnlyList<TicketSummary> Items, int Total, int Page, int PageSize);
