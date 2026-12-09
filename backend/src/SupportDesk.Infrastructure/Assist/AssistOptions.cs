namespace SupportDesk.Infrastructure.Assist;

public sealed class AssistOptions
{
    public const string SectionName = "Assist";

    public AssistMode Mode { get; init; } = AssistMode.Auto;

    public string Model { get; init; } = "claude-opus-5-5";

    // Hard limit for one model call from start to finish; when it passes, the rules assistant answers instead.
    public int TimeoutSeconds { get; init; } = 12;

    public AssistRateLimitOptions RateLimit { get; init; } = new();
}

// Assist calls a paid model, so each client address gets a fixed number of calls per window.
public sealed class AssistRateLimitOptions
{
    public int PermitLimit { get; init; } = 20;

    public int WindowSeconds { get; init; } = 60;

    public int QueueLimit { get; init; }
}
