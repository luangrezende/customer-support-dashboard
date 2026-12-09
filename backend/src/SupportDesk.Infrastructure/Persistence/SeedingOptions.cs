namespace SupportDesk.Infrastructure.Persistence;

public sealed class SeedingOptions
{
    public const string SectionName = "Seeding";

    public bool Enabled { get; init; } = true;
}
