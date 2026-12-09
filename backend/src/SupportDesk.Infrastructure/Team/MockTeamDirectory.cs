using SupportDesk.Application.Team;

namespace SupportDesk.Infrastructure.Team;

public sealed class MockTeamDirectory : ITeamDirectory
{
    public IReadOnlyList<string> Members { get; } =
        ["Ana Souza", "Ben Carter", "Chloe Martin", "Diego Ramos", "Emma Wilson"];
}
