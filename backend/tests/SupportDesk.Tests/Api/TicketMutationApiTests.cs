using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SupportDesk.Tests.Api;

public sealed class TicketMutationApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Creating_a_ticket_returns_201_with_a_location_and_the_detail()
    {
        _client.DefaultRequestHeaders.Remove("X-Actor");
        _client.DefaultRequestHeaders.Add("X-Actor", "Ana Souza");

        var response = await _client.PostAsJsonAsync("/api/tickets", new
        {
            title = "Printer is on fire",
            description = "Smoke everywhere.",
            customerName = "Priya Nair",
            priority = "High",
        });
        var ticket = await response.ReadAsync();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith($"/api/tickets/{(int)ticket["id"]!}", response.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.Equal("Open", (string)ticket["status"]!);
        Assert.Equal(1, (int)ticket["version"]!);
        Assert.Equal("created", (string)ticket["history"]![0]!["kind"]!);
        Assert.Equal("Ana Souza", (string)ticket["history"]![0]!["actor"]!);
    }

    [Fact]
    public async Task Validation_errors_are_problem_details_with_a_code_and_camel_case_keys()
    {
        var response = await _client.PostAsJsonAsync("/api/tickets", new { title = "x", description = "", priority = "High" });
        var problem = await response.ReadAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("VALIDATION_FAILED", (string)problem["code"]!);
        Assert.NotNull(problem["traceId"]);
        Assert.NotNull(problem["errors"]!["title"]);
        Assert.NotNull(problem["errors"]!["description"]);
    }

    [Theory]
    [InlineData("""{"title":"Valid title","description":"d","customerName":"P","priority":"Urgent"}""")]
    [InlineData("""{"title":"Valid title","description":"d","customerName":"P","priority":2}""")]
    [InlineData("{ not json")]
    public async Task Unreadable_bodies_and_unknown_enum_values_are_400_not_500(string body)
    {
        var response = await _client.PostAsync("/api/tickets", ApiClient.Json(body));
        var problem = await response.ReadAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", (string)problem["code"]!);
        Assert.DoesNotContain("SupportDesk", problem.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_tickets_are_404_with_a_code()
    {
        var response = await _client.GetAsync("/api/tickets/424242");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("TICKET_NOT_FOUND", (string)(await response.ReadAsync())["code"]!);
    }

    [Fact]
    public async Task Patch_with_a_stale_version_is_409_and_reports_the_current_version()
    {
        var ticket = await _client.CreateTicketAsync("Stale patch");
        var id = (int)ticket["id"]!;
        Assert.Equal(HttpStatusCode.OK, (await _client.PatchAsync(id, """{"version":1,"title":"Edited title"}""")).StatusCode);

        var response = await _client.PatchAsync(id, """{"version":1,"title":"Edited again"}""");
        var problem = await response.ReadAsync();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("TICKET_VERSION_CONFLICT", (string)problem["code"]!);
        Assert.Equal(2, (int)problem["currentVersion"]!);
    }

    [Fact]
    public async Task Patch_distinguishes_absent_null_and_blank()
    {
        var ticket = await _client.CreateTicketAsync("Presence aware", assignee: "Ana Souza");
        var id = (int)ticket["id"]!;

        var unassigned = await (await _client.PatchAsync(id, """{"version":1,"assignee":null}""")).ReadAsync();
        Assert.Null(unassigned["assignee"]);
        Assert.Equal(2, (int)unassigned["version"]!);
        Assert.Equal("Presence aware", (string)unassigned["title"]!);

        var blank = await _client.PatchAsync(id, """{"version":2,"assignee":" "}""");
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);

        var clearedName = await _client.PatchAsync(id, """{"version":2,"customerName":null}""");
        Assert.Equal(HttpStatusCode.BadRequest, clearedName.StatusCode);

        var noOp = await (await _client.PatchAsync(id, """{"version":2,"assignee":null}""")).ReadAsync();
        Assert.Equal(2, (int)noOp["version"]!);

        var missingVersion = await _client.PatchAsync(id, """{"title":"No version"}""");
        Assert.Equal(HttpStatusCode.BadRequest, missingVersion.StatusCode);
    }

    [Fact]
    public async Task Delete_needs_the_version_then_returns_204_and_afterwards_404()
    {
        var id = (int)(await _client.CreateTicketAsync("To delete"))["id"]!;

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.DeleteAsync($"/api/tickets/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync($"/api/tickets/{id}?version=9")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/tickets/{id}?version=1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/api/tickets/{id}?version=1")).StatusCode);
    }

    [Fact]
    public async Task Comments_can_be_added_listed_and_deleted_and_take_the_author_from_the_actor()
    {
        var id = (int)(await _client.CreateTicketAsync("With comments"))["id"]!;
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tickets/{id}/comments")
        {
            Content = ApiClient.Json("""{"body":"On it."}"""),
        };
        request.Headers.Add("X-Actor", "Diego Ramos");

        var created = await _client.SendAsync(request);
        var comment = await created.ReadAsync();

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("Diego Ramos", (string)comment["author"]!);

        var list = await (await _client.GetAsync($"/api/tickets/{id}/comments")).ReadAsync();
        Assert.Single(list.AsArray());

        var commentId = (int)comment["id"]!;
        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/tickets/{id}/comments/{commentId}")).StatusCode);
        var again = await _client.DeleteAsync($"/api/tickets/{id}/comments/{commentId}");
        Assert.Equal("COMMENT_NOT_FOUND", (string)(await again.ReadAsync())["code"]!);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/tickets/424242/comments")).StatusCode);
    }

    [Fact]
    public async Task Bulk_update_returns_the_updated_summaries()
    {
        var first = (int)(await _client.CreateTicketAsync("Bulk one"))["id"]!;
        var second = (int)(await _client.CreateTicketAsync("Bulk two"))["id"]!;

        var response = await _client.PostAsync(
            "/api/tickets/bulk",
            ApiClient.Json($$"""{"items":[{"id":{{first}},"version":1},{"id":{{second}},"version":1}],"status":"InProgress","assignee":"Emma Wilson"}"""));
        var body = await response.ReadAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = body["updated"]!.AsArray();
        Assert.Equal(2, updated.Count);
        Assert.All(updated, t =>
        {
            Assert.Equal("InProgress", (string)t!["status"]!);
            Assert.Equal("Emma Wilson", (string)t["assignee"]!);
            Assert.Equal(2, (int)t["version"]!);
        });
    }

    [Fact]
    public async Task Bulk_update_conflicts_and_missing_tickets_change_nothing()
    {
        var first = (int)(await _client.CreateTicketAsync("Bulk three"))["id"]!;
        var second = (int)(await _client.CreateTicketAsync("Bulk four"))["id"]!;
        await _client.PatchAsync(second, """{"version":1,"title":"Edited meanwhile"}""");

        var conflict = await _client.PostAsync(
            "/api/tickets/bulk",
            ApiClient.Json($$"""{"items":[{"id":{{first}},"version":1},{"id":{{second}},"version":1}],"status":"Closed"}"""));
        var conflictBody = await conflict.ReadAsync();
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal("TICKET_VERSION_CONFLICT", (string)conflictBody["code"]!);
        Assert.Equal(second, (int)conflictBody["conflicts"]![0]!);

        var missing = await _client.PostAsync(
            "/api/tickets/bulk", ApiClient.Json($$"""{"items":[{"id":{{first}},"version":1},{"id":777777,"version":1}],"status":"Closed"}"""));
        var missingBody = await missing.ReadAsync();
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(777777, (int)missingBody["missing"]![0]!);

        var untouched = await (await _client.GetAsync($"/api/tickets/{first}")).ReadAsync();
        Assert.Equal("Open", (string)untouched["status"]!);
    }

    [Fact]
    public async Task Team_and_assist_endpoints_answer_with_the_rules_provider()
    {
        var team = await (await _client.GetAsync("/api/team")).ReadAsync();
        Assert.Equal(5, team.AsArray().Count);

        var triage = await (await _client.PostAsync(
            "/api/assist/triage", ApiClient.Json("""{"title":"Cannot log in","description":"Locked out of my account, urgent"}"""))).ReadAsync();
        Assert.Equal("rules", (string)triage["source"]!);
        Assert.Equal("High", (string)triage["priority"]!);

        var id = (int)(await _client.CreateTicketAsync("Assist me"))["id"]!;
        Assert.Equal("rules", (string)(await (await _client.PostAsync($"/api/tickets/{id}/assist/summary", null)).ReadAsync())["source"]!);
        Assert.Equal("rules", (string)(await (await _client.PostAsync($"/api/tickets/{id}/assist/reply", null)).ReadAsync())["source"]!);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsync("/api/tickets/424242/assist/summary", null)).StatusCode);
    }
}
