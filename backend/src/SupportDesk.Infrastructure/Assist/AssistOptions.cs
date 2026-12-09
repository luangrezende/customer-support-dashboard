namespace SupportDesk.Infrastructure.Assist;

public sealed class AssistOptions
{
    public const string SectionName = "Assist";

    public AssistMode Mode { get; init; } = AssistMode.Auto;

    public string Model { get; init; } = "claude-opus-5-5";

    // Hard limit for one model call from start to finish; when it passes, the rules assistant answers instead.
    public int TimeoutSeconds { get; init; } = 12;
}
