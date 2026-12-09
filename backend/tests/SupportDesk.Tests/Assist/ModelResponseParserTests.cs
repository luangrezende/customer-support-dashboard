using System.Text.Json;
using SupportDesk.Application.Assist;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Assist;

namespace SupportDesk.Tests.Assist;

public sealed class ModelResponseParserTests
{
    [Fact]
    public void A_valid_triage_answer_is_parsed()
    {
        var result = ModelResponseParser.ParseTriage(
            """{"priority":"High","category":"FeatureRequest","sentiment":"frustrated","rationale":"Blocked login."}""");

        Assert.Equal(TicketPriority.High, result.Priority);
        Assert.Equal(TicketCategory.FeatureRequest, result.Category);
        Assert.Equal(Sentiment.Frustrated, result.Sentiment);
        Assert.Equal(AssistSource.Model, result.Source);
    }

    [Theory]
    [InlineData("""{"priority":"Critical","category":"Billing","sentiment":"calm","rationale":"x"}""")]
    [InlineData("""{"priority":"1","category":"Billing","sentiment":"calm","rationale":"x"}""")]
    [InlineData("""{"priority":"High","category":"Billing","sentiment":"calm"}""")]
    [InlineData("""{"priority":"High","category":"Billing","sentiment":"calm","rationale":"  "}""")]
    [InlineData("""{"priority":"High","category":"Billing","sentiment":"calm","rationale":7}""")]
    public void An_answer_that_breaks_the_schema_is_rejected(string json) =>
        Assert.Throws<AssistResponseException>(() => ModelResponseParser.ParseTriage(json));

    [Fact]
    public void Text_that_is_not_json_is_rejected() =>
        Assert.ThrowsAny<JsonException>(() => ModelResponseParser.ParseTriage("I think this is high priority."));

    [Fact]
    public void Summary_and_reply_answers_are_parsed_and_length_checked()
    {
        var summary = ModelResponseParser.ParseSummary("""{"summary":"Export fails.","nextStep":"Reproduce it."}""");
        var reply = ModelResponseParser.ParseReply("""{"draft":"Hi Priya, we are on it."}""");

        Assert.Equal("Reproduce it.", summary.NextStep);
        Assert.Equal("Hi Priya, we are on it.", reply.Draft);
        Assert.Throws<AssistResponseException>(() => ModelResponseParser.ParseReply($$"""{"draft":"{{new string('a', 3001)}}"}"""));
    }

    [Fact]
    public void Contact_details_and_secrets_are_redacted_before_sending()
    {
        var text = PiiRedactor.Redact(
            "Mail priya@example.com or call +1 415 555 0100. Card 4242 4242 4242 4242, key sk-live_abcdef123456. Thanks, Priya Nair",
            "Priya Nair");

        Assert.DoesNotContain("priya@example.com", text, StringComparison.Ordinal);
        Assert.DoesNotContain("555 0100", text, StringComparison.Ordinal);
        Assert.DoesNotContain("4242", text, StringComparison.Ordinal);
        Assert.DoesNotContain("abcdef123456", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Priya Nair", text, StringComparison.Ordinal);
        Assert.Contains("[customer]", text, StringComparison.Ordinal);
    }
}
