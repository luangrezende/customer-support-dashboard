namespace SupportDesk.Infrastructure.Persistence;

// Records that a named seed has been applied, so deleting the demo tickets does not bring them back on restart.
public sealed class SeedMarker
{
    public required string Name { get; init; }

    public DateTime AppliedAt { get; init; }
}
