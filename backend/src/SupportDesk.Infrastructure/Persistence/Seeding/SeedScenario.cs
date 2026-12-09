using SupportDesk.Domain.Enums;

namespace SupportDesk.Infrastructure.Persistence.Seeding;

internal sealed record SeedScenario(
    int Customer,
    string Title,
    string Description,
    TicketCategory Category,
    TicketPriority Priority,
    double AgeHours,
    TicketStatus Status,
    string? Assignee);
