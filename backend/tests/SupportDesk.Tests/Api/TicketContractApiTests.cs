using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using SupportDesk.Api.Http;

namespace SupportDesk.Tests.Api;

public sealed class TicketContractApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Clearing_the_name_of_a_ticket_that_has_an_email_succeeds_and_clearing_both_is_rejected()
    {
        var id = (int)(await _client.CreateTicketAsync("Contact rules", customerEmail: "priya@example.com"))["id"]!;

        var cleared = await _client.PatchAsync(id, """{"version":1,"customerName":null}""");
        var body = await cleared.ReadAsync();
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Null(body["customerName"]);
        Assert.Equal("priya@example.com", (string)body["customerEmail"]!);

        var both = await _client.PatchAsync(id, """{"version":2,"customerEmail":null}""");
        var problem = await both.ReadAsync();
        Assert.Equal(HttpStatusCode.BadRequest, both.StatusCode);
        Assert.Equal("VALIDATION_FAILED", (string)problem["code"]!);
        Assert.NotNull(problem["errors"]!["customerName"]);
        Assert.NotNull(problem["errors"]!["customerEmail"]);
    }

    [Theory]
    [InlineData("""{"version":1,"customerName":""}""", "customerName")]
    [InlineData("""{"version":1,"customerEmail":"  "}""", "customerEmail")]
    public async Task A_blank_contact_value_is_rejected_on_its_own_key(string patch, string key)
    {
        var id = (int)(await _client.CreateTicketAsync("Blank contact", customerEmail: "priya@example.com"))["id"]!;

        var response = await _client.PatchAsync(id, patch);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull((await response.ReadAsync())["errors"]![key]);
    }

    [Fact]
    public async Task Create_needs_a_name_or_an_email()
    {
        var response = await _client.PostAsync(
            "/api/tickets", ApiClient.Json("""{"title":"No contact","description":"d","priority":"Low"}"""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull((await response.ReadAsync())["errors"]!["customerName"]);
    }

    [Fact]
    public async Task Reprioritizing_a_resolved_ticket_keeps_the_sla_met()
    {
        var ticket = await _client.CreateTicketAsync("Resolved then raised", "Low");
        var id = (int)ticket["id"]!;
        var due = (string)ticket["dueAt"]!;
        factory.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(HttpStatusCode.OK, (await _client.PatchAsync(id, """{"version":1,"status":"Resolved"}""")).StatusCode);
        factory.Clock.Advance(TimeSpan.FromHours(30));

        var raised = await (await _client.PatchAsync(id, """{"version":2,"priority":"High"}""")).ReadAsync();

        Assert.Equal("High", (string)raised["priority"]!);
        Assert.Equal(due, (string)raised["dueAt"]!);
        Assert.Equal("met", (string)raised["slaState"]!);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=10001")]
    [InlineData("page=2147483647&pageSize=100")]
    public async Task Pages_are_bounded(string query)
    {
        var response = await _client.GetAsync($"/api/tickets?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_list_items_have_summary_fields_and_no_description()
    {
        await _client.CreateTicketAsync("Summary shape");

        var page = await (await _client.GetAsync("/api/tickets?pageSize=5")).ReadAsync();

        var item = page["items"]![0]!.AsObject();
        Assert.False(item.ContainsKey("description"));
        Assert.True(item.ContainsKey("commentCount"));
        Assert.True(item.ContainsKey("slaState"));
    }

    [Fact]
    public void Model_state_keys_that_normalize_to_the_same_field_are_merged()
    {
        var modelState = new ModelStateDictionary();
        modelState.AddModelError("$.title", "The value is not valid.");
        modelState.AddModelError("title", "Title is required.");
        modelState.AddModelError("$", "Body is not valid.");
        var context = new ActionContext(new DefaultHttpContext(), new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor(), modelState);

        var result = Assert.IsType<ObjectResult>(InvalidModelStateResponse.Create(context));
        var errors = (IReadOnlyDictionary<string, string[]>)Assert.IsType<ProblemDetails>(result.Value).Extensions["errors"]!;

        Assert.Equal(["The value is not valid.", "Title is required."], errors["title"].Order());
        Assert.Contains("request", errors.Keys);
    }

    [Fact]
    public async Task A_request_cancelled_by_the_client_is_not_logged_as_an_error_or_turned_into_a_500()
    {
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();
        var logger = new RecordingLogger();
        var context = new DefaultHttpContext { RequestAborted = aborted.Token };

        var handled = await new GlobalExceptionHandler(logger).TryHandleAsync(
            context, new OperationCanceledException(aborted.Token), CancellationToken.None);

        Assert.True(handled);
        Assert.NotEqual(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.DoesNotContain(LogLevel.Error, logger.Levels);
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task Other_exceptions_are_still_logged_and_answered_with_a_500_problem()
    {
        var logger = new RecordingLogger();
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await new GlobalExceptionHandler(logger).TryHandleAsync(
            context, new InvalidOperationException("boom"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Contains(LogLevel.Error, logger.Levels);
    }

    private sealed class RecordingLogger : ILogger<GlobalExceptionHandler>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Levels.Add(logLevel);
    }
}
