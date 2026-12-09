using System.Text.Json;

namespace SupportDesk.Infrastructure.Assist;

internal static class AssistSchemas
{
    public static readonly IReadOnlyDictionary<string, JsonElement> Triage = Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["priority", "category", "sentiment", "rationale"],
          "properties": {
            "priority": { "type": "string", "enum": ["Low", "Medium", "High"] },
            "category": { "type": "string", "enum": ["General", "Billing", "Technical", "Account", "FeatureRequest"] },
            "sentiment": { "type": "string", "enum": ["calm", "concerned", "frustrated"] },
            "rationale": { "type": "string" }
          }
        }
        """);

    public static readonly IReadOnlyDictionary<string, JsonElement> Summary = Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["summary", "nextStep"],
          "properties": {
            "summary": { "type": "string" },
            "nextStep": { "type": "string" }
          }
        }
        """);

    public static readonly IReadOnlyDictionary<string, JsonElement> Reply = Parse("""
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["draft"],
          "properties": {
            "draft": { "type": "string" }
          }
        }
        """);

    private static Dictionary<string, JsonElement> Parse(string schema) =>
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(schema)!;
}
