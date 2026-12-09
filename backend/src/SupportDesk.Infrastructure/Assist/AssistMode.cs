namespace SupportDesk.Infrastructure.Assist;

public enum AssistMode
{
    // Model when ANTHROPIC_API_KEY is set, rules otherwise.
    Auto,
    Model,
    Rules,
}
