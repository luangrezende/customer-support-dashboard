namespace SupportDesk.Infrastructure.Assist;

public sealed class AssistOptions
{
    public const string SectionName = "Assist";

    public string Model { get; init; } = "claude-haiku-5-5";

    public int MaxTokens { get; init; } = 600;
}
