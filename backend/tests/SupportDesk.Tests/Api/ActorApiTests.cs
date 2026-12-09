using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SupportDesk.Tests.Api;

public sealed class ActorApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ActorApiTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Theory]
    [InlineData("Ana Souza", "Ana Souza")]
    [InlineData("ana souza", "Ana Souza")]
    [InlineData("  BEN CARTER ", "Ben Carter")]
    [InlineData("support manager", "Support Manager")]
    [InlineData("Support Manager", "Support Manager")]
    public async Task A_known_actor_is_recorded_under_its_canonical_name(string header, string expected)
    {
        var response = await CreateAsync(header);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(expected, (string?)(await response.ReadAsync())["history"]![0]!["actor"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_missing_or_blank_actor_is_the_support_manager(string? header)
    {
        var response = await CreateAsync(header);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Support Manager", (string?)(await response.ReadAsync())["history"]![0]!["actor"]);
    }

    [Theory]
    [InlineData("Mallory")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("Ana Souza and friends")]
    public async Task An_unknown_actor_is_rejected_with_a_problem(string header)
    {
        var response = await CreateAsync(header);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("UNKNOWN_ACTOR", (string?)(await response.ReadAsync())["code"]);
    }

    [Fact]
    public async Task An_unknown_actor_cannot_comment_update_or_delete()
    {
        var ticket = await _client.CreateTicketAsync("Needs a reply");
        var id = (int)ticket["id"]!;

        using var comment = new HttpRequestMessage(HttpMethod.Post, $"/api/tickets/{id}/comments") { Content = ApiClient.Json("""{"body":"Hello"}""") };
        comment.Headers.Add("X-Actor", "Mallory");
        using var update = new HttpRequestMessage(HttpMethod.Patch, $"/api/tickets/{id}") { Content = ApiClient.Json("""{"version":1,"priority":"High"}""") };
        update.Headers.Add("X-Actor", "Mallory");
        using var delete = new HttpRequestMessage(HttpMethod.Delete, $"/api/tickets/{id}?version=1");
        delete.Headers.Add("X-Actor", "Mallory");

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(comment)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(update)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(delete)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/tickets/{id}")).StatusCode);
    }

    private async Task<HttpResponseMessage> CreateAsync(string? actor)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tickets")
        {
            Content = JsonContent.Create(new JsonObject
            {
                ["title"] = "Export fails",
                ["description"] = "Details about the export.",
                ["customerName"] = "Priya Nair",
                ["customerEmail"] = null,
                ["priority"] = "Medium",
                ["category"] = "General",
                ["assignee"] = "Ana Souza",
            }),
        };
        if (actor is not null)
        {
            request.Headers.TryAddWithoutValidation("X-Actor", actor);
        }

        return await _client.SendAsync(request);
    }
}
