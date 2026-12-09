namespace SupportDesk.Application.Tickets.Dtos;

public sealed record TicketOverview(
    int Open,
    int InProgress,
    int ResolvedToday,
    int CreatedToday,
    int Unassigned,
    int AtRisk,
    int Breached,
    int NeedsAttention,
    PriorityCounts ByPriority,
    IReadOnlyList<WorkloadRow> Workload,
    IReadOnlyList<TrendPoint> Trend);
