using System.Text.Json;
using SupportDesk.Application.Assist;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Infrastructure.Assist;

// The structured-output schema constrains the model, but the answer is validated again here because the
// result is shown to customers' agents and stored in drafts.
internal static class ModelResponseParser
{
    private const int RationaleLimit = 600;
    private const int SummaryLimit = 900;
    private const int NextStepLimit = 400;
    private const int DraftLimit = 3000;

    public static TriageSuggestion ParseTriage(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        return new TriageSuggestion(
            ReadEnum<TicketPriority>(root, "priority"),
            ReadEnum<TicketCategory>(root, "category"),
            ReadEnum<Sentiment>(root, "sentiment"),
            ReadText(root, "rationale", RationaleLimit),
            AssistSource.Model);
    }

    public static AssistSummary ParseSummary(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        return new AssistSummary(
            ReadText(root, "summary", SummaryLimit),
            ReadText(root, "nextStep", NextStepLimit),
            AssistSource.Model);
    }

    public static AssistReplyDraft ParseReply(string json)
    {
        using var document = JsonDocument.Parse(json);

        return new AssistReplyDraft(ReadText(document.RootElement, "draft", DraftLimit), AssistSource.Model);
    }

    private static string ReadText(JsonElement root, string name, int limit)
    {
        var value = ReadString(root, name).Trim();
        if (value.Length == 0 || value.Length > limit)
        {
            throw new AssistResponseException($"'{name}' must be between 1 and {limit} characters.");
        }

        return value;
    }

    private static TEnum ReadEnum<TEnum>(JsonElement root, string name)
        where TEnum : struct, Enum
    {
        var text = ReadString(root, name);
        if (!Enum.TryParse<TEnum>(text, ignoreCase: true, out var value) || !Enum.IsDefined(value) || char.IsDigit(text[0]))
        {
            throw new AssistResponseException($"'{name}' is not a known value.");
        }

        return value;
    }

    private static string ReadString(JsonElement root, string name)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty(name, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            throw new AssistResponseException($"'{name}' is missing or not a string.");
        }

        return property.GetString()!;
    }
}
