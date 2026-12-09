using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace SupportDesk.Tests.Api;

internal static class ApiClient
{
    public static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    public static async Task<JsonNode> ReadAsync(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonNode>())!;

    public static async Task<JsonNode> CreateTicketAsync(
        this HttpClient client,
        string title,
        string priority = "Medium",
        string category = "General",
        string? assignee = null,
        string customerName = "Priya Nair",
        string? customerEmail = null)
    {
        var body = new JsonObject
        {
            ["title"] = title,
            ["description"] = $"Details about {title}.",
            ["customerName"] = customerName,
            ["customerEmail"] = customerEmail,
            ["priority"] = priority,
            ["category"] = category,
            ["assignee"] = assignee,
        };

        var response = await client.PostAsJsonAsync("/api/tickets", body);
        response.EnsureSuccessStatusCode();

        return await response.ReadAsync();
    }

    public static async Task<HttpResponseMessage> PatchAsync(this HttpClient client, int id, string json) =>
        await client.PatchAsync($"/api/tickets/{id}", Json(json));
}
