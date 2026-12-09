using System.Net;
using System.Text;
using Anthropic;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Assist;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Assist;

namespace SupportDesk.Tests.Assist;

// The SDK talks to a stub handler, so no request leaves the machine.
public sealed class ModelAssistantTests
{
    private static ModelAssistant Create(StubHandler handler) =>
        new(
            new AnthropicClient
            {
                ApiKey = "test-key",
                BaseUrl = "http://stub.test",
                HttpClient = new HttpClient(handler),
                MaxRetries = 0,
            },
            Options.Create(new AssistOptions()),
            NullLogger<ModelAssistant>.Instance);

    [Fact]
    public async Task A_structured_answer_becomes_a_triage_suggestion_and_the_request_is_redacted()
    {
        var handler = new StubHandler(Answer("end_turn", """{"priority":"High","category":"Account","sentiment":"concerned","rationale":"Locked out."}"""));

        var result = await Create(handler).TriageAsync(
            new TriageRequest("Cannot log in", "Write to priya@example.com or call +1 415 555 0100"), CancellationToken.None);

        Assert.Equal(TicketPriority.High, result.Priority);
        Assert.Equal(AssistSource.Model, result.Source);
        Assert.DoesNotContain("priya@example.com", handler.RequestBody, StringComparison.Ordinal);
        Assert.Contains("<ticket>", handler.RequestBody, StringComparison.Ordinal);
        Assert.Contains("output_config", handler.RequestBody, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("refusal")]
    [InlineData("max_tokens")]
    public async Task Refusals_and_truncated_answers_are_treated_as_provider_failures(string stopReason)
    {
        var handler = new StubHandler(Answer(stopReason, """{"priority":"High"}"""));

        await Assert.ThrowsAsync<AssistRefusedException>(
            () => Create(handler).TriageAsync(new TriageRequest("Title", "Description"), CancellationToken.None));
    }

    private static string Answer(string stopReason, string text) =>
        $$$"""
        {"id":"msg_1","type":"message","role":"assistant","model":"claude-opus-5-5",
         "content":[{"type":"text","text":{{{System.Text.Json.JsonSerializer.Serialize(text)}}}}],
         "stop_reason":"{{{stopReason}}}","stop_sequence":null,
         "usage":{"input_tokens":10,"output_tokens":10}}
        """;

    private sealed class StubHandler(string responseBody) : HttpMessageHandler
    {
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json"),
            };
        }
    }
}
