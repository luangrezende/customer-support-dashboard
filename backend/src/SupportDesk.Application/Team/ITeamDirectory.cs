namespace SupportDesk.Application.Team;

public interface ITeamDirectory
{
    IReadOnlyList<string> Members { get; }
}
