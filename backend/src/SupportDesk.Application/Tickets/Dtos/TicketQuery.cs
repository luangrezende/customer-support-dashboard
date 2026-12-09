using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

public sealed record TicketQuery(
    IReadOnlyList<TicketStatus>? Status = null,
    IReadOnlyList<TicketPriority>? Priority = null,
    IReadOnlyList<TicketCategory>? Category = null,
    string? Assignee = null,
    IReadOnlyList<SlaState>? Sla = null,
    string? Q = null,
    TicketSortField Sort = TicketSortField.CreatedAt,
    SortDirection Dir = SortDirection.Desc,
    int Page = 1,
    int PageSize = 25)
{
    public const string UnassignedFilter = "unassigned";
}
