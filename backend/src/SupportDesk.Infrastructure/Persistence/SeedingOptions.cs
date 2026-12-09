namespace SupportDesk.Infrastructure.Persistence;

public sealed class SeedingOptions
{
    public const string SectionName = "Seeding";

    public bool Enabled { get; init; } = true;

    // Drops and recreates the database on start, which brings the demo data back relative to the current time.
    public bool ResetOnStart { get; init; }
}
