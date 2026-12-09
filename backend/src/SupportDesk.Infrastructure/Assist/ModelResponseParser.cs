using System.Text.Json;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Comments;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Infrastructure.Assist;

// The structured-output schema constrains the model, but the answer is validated again here because the
// result is shown to customers' agents and stored in drafts. Property names and enum values mirror AssistSchemas.
internal static class ModelResponseParser
{
    private const int RationaleLimit = 600;
    private const int SummaryLimit = 900;
    private const int NextStepLimit = 400;

    // A draft is meant to be pasted into a comment, so it must fit the comment box.
    private const int DraftLimit = AddCommentRequestValidator.BodyMaxLength;

    private static readonly Dictionary<string, TicketPriority> Priorities = new(StringComparer.Ordinal)
    {
        ["Low"] = TicketPriority.Low,
        ["Medium"] = TicketPriority.Medium,
        ["High"] = TicketPriority.High,
    };

    private static readonly Dictionary<string, TicketCategory> Categories = new(StringComparer.Ordinal)
    {
        ["General"] = TicketCategory.General,
        ["Billing"] = TicketCategory.Billing,
        ["Technical"] = TicketCategory.Technical,
        ["Account"] = TicketCategory.Account,
        ["FeatureRequest"] = TicketCategory.FeatureRequest,
    };

    private static readonly Dictionary<string, Sentiment> Sentiments = new(StringComparer.Ordinal)
    {
        ["calm"] = Sentiment.Calm,
        ["concerned"] = Sentiment.Concerned,
        ["frustrated"] = Sentiment.Frustrated,
    };

    public static TriageSuggestion ParseTriage(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = ReadObject(document, "priority", "category", "sentiment", "rationale");

        return new TriageSuggestion(
            ReadChoice(root, "priority", Priorities),
            ReadChoice(root, "category", Categories),
            ReadChoice(root, "sentiment", Sentiments),
            ReadText(root, "rationale", RationaleLimit),
            AssistSource.Model);
    }

    public static AssistSummary ParseSummary(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = ReadObject(document, "summary", "nextStep");

        return new AssistSummary(
            ReadText(root, "summary", SummaryLimit),
            ReadText(root, "nextStep", NextStepLimit),
            AssistSource.Model);
    }

    public static AssistReplyDraft ParseReply(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = ReadObject(document, "draft");

        return new AssistReplyDraft(ReadText(root, "draft", DraftLimit), AssistSource.Model);
    }

    // The schema says additionalProperties: false, so anything extra means the answer is not what was asked for.
    private static JsonElement ReadObject(JsonDocument document, params string[] allowed)
    {
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new AssistResponseException("The answer is not a JSON object.");
        }

        foreach (var property in root.EnumerateObject())
        {
            if (!allowed.Contains(property.Name, StringComparer.Ordinal))
            {
                throw new AssistResponseException($"Unexpected property '{property.Name}'.");
            }
        }

        return root;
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

    private static T ReadChoice<T>(JsonElement root, string name, Dictionary<string, T> allowed) =>
        allowed.TryGetValue(ReadString(root, name), out var value)
            ? value
            : throw new AssistResponseException($"'{name}' is not a known value.");

    private static string ReadString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.String)
        {
            throw new AssistResponseException($"'{name}' is missing or not a string.");
        }

        return property.GetString()!;
    }
}
