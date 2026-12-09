using SupportDesk.Domain.Enums;

namespace SupportDesk.Infrastructure.Persistence.Seeding;

internal sealed record SeedScenario(
    int Customer,
    string Title,
    string Description,
    TicketCategory Category,
    TicketPriority Priority);

internal sealed record SeedActive(double Share, string? Assignee, bool Started = true);
