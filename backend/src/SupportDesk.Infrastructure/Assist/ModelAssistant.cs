using System.Text.Json;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Infrastructure.Assist;

public sealed class ModelAssistant(IAnthropicClient client, IOptions<AssistOptions> options, ILogger<ModelAssistant> logger) : IAssistant
{
    private const int TriageMaxTokens = 1024;
    private const int SummaryMaxTokens = 1536;
    private const int ReplyMaxTokens = 2048;

    // Limits on what leaves the service, whatever the ticket holds.
    private const int TitleLimit = 200;
    private const int DescriptionLimit = 4000;
    private const int CommentsSent = 10;
    private const int CommentLimit = 1000;

    // Serialising the ticket as JSON escapes quotes and angle brackets, so customer text cannot close or fake
    // any structure in the prompt.
    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web);

    public async Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(
            new
            {
                title = Clip(PiiRedactor.Redact(request.Title), TitleLimit),
                description = Clip(PiiRedactor.Redact(request.Description), DescriptionLimit),
            },
            PayloadOptions);

        return ModelResponseParser.ParseTriage(
            await CompleteAsync(AssistPrompts.TriagePromptV2, payload, AssistSchemas.Triage, TriageMaxTokens, cancellationToken));
    }

    public async Task<AssistSummary> SummarizeAsync(TicketDetail ticket, CancellationToken cancellationToken) =>
        ModelResponseParser.ParseSummary(
            await CompleteAsync(AssistPrompts.SummaryPromptV2, Describe(ticket), AssistSchemas.Summary, SummaryMaxTokens, cancellationToken));

    public async Task<AssistReplyDraft> DraftReplyAsync(TicketDetail ticket, CancellationToken cancellationToken)
    {
        var reply = ModelResponseParser.ParseReply(
            await CompleteAsync(AssistPrompts.ReplyPromptV2, Describe(ticket), AssistSchemas.Reply, ReplyMaxTokens, cancellationToken));

        var firstName = ticket.CustomerName?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";

        return reply with { Draft = reply.Draft.Replace(PiiRedactor.CustomerPlaceholder, firstName, StringComparison.Ordinal) };
    }

    private async Task<string> CompleteAsync(
        string system, string payload, IReadOnlyDictionary<string, JsonElement> schema, int maxTokens, CancellationToken cancellationToken)
    {
        // One deadline for the whole call. When it fires the caller's token is still live, which is how
        // FallbackAssistant tells it apart from the caller giving up.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));

        var message = await client.Beta.Messages.Create(
            new MessageCreateParams
            {
                Model = options.Value.Model,
                MaxTokens = maxTokens,
                System = system,
                Messages = [new BetaUserMessageParam { Content = payload }],
                OutputConfig = new() { Effort = Effort.Low, Format = new BetaJsonOutputFormat { Schema = schema } },
                Betas = ["server-side-fallback-2026-07-01"],
                Fallbacks = new Default(),
            },
            deadline.Token);

        // With the fallback beta the model that answered can differ from the one requested.
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("Assist answer served by model {Model}", message.Model);
        }

        var stopReason = message.StopReason?.Raw();
        if (stopReason is "refusal" or "max_tokens")
        {
            throw new AssistIncompleteResponseException(stopReason);
        }

        if (stopReason != "end_turn")
        {
            throw new AssistResponseException($"Unexpected stop reason '{stopReason ?? "none"}'.");
        }

        if (message.Content is not [var only] || !only.TryPickText(out var text))
        {
            throw new AssistResponseException("The response must hold exactly one text block.");
        }

        return text.Text;
    }

    private static string Describe(TicketDetail ticket)
    {
        var customer = ticket.CustomerName;

        return JsonSerializer.Serialize(
            new
            {
                customer = PiiRedactor.CustomerPlaceholder,
                title = Clip(PiiRedactor.Redact(ticket.Title, customer), TitleLimit),
                status = ticket.Status.ToString(),
                priority = ticket.Priority.ToString(),
                category = ticket.Category.ToString(),
                description = Clip(PiiRedactor.Redact(ticket.Description, customer), DescriptionLimit),
                comments = ticket.Comments.TakeLast(CommentsSent).Select(comment => new
                {
                    from = string.Equals(comment.Author, customer, StringComparison.OrdinalIgnoreCase) ? "customer" : "agent",
                    text = Clip(PiiRedactor.Redact(comment.Body, customer), CommentLimit),
                }),
            },
            PayloadOptions);
    }

    // Clips after redaction so a cut can never leave half of a pattern the redactor would have caught.
    private static string Clip(string text, int limit)
    {
        if (text.Length <= limit)
        {
            return text;
        }

        var end = char.IsHighSurrogate(text[limit - 1]) ? limit - 1 : limit;

        return text[..end];
    }
}
