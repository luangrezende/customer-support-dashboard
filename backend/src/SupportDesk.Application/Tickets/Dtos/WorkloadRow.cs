namespace SupportDesk.Application.Tickets.Dtos;

// Assignee is null for the row that counts tickets nobody owns.
public sealed record WorkloadRow(string? Assignee, int Open, int AtRisk, int Breached);
