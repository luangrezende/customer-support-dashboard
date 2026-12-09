namespace SupportDesk.Infrastructure.Persistence;

public sealed class DemoRefreshOptions
{
    public const string SectionName = "Demo";

    // Hours after seeding when the sample data is replaced with a fresh copy built around the current time; 0 turns
    // the refresh off. Only a database that holds the demo seed is ever refreshed.
    public double RefreshAfterHours { get; init; }

    // The refresh also waits until nothing has changed for this long, so it does not land in the middle of a session.
    public int QuietMinutes { get; init; } = 30;
}
