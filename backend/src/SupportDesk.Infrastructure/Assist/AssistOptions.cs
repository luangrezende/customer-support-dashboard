namespace SupportDesk.Infrastructure.Assist;

public sealed class AssistOptions
{
    public const string SectionName = "Assist";

    public AssistMode Mode { get; init; } = AssistMode.Auto;

    public string Model { get; init; } = "claude-opus-5-5";

    public int TimeoutSeconds { get; init; } = 15;

    public int MaxRetries { get; init; } = 1;
}
