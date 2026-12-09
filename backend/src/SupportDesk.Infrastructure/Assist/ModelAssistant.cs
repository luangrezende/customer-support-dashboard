using System.Globalization;
using System.Text;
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
    private const int CommentsSent = 8;

    public async Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken)
    {
        var text = $"""
            <ticket>
            Title: {PiiRedactor.Redact(request.Title)}
            Description: {PiiRedactor.Redact(request.Description)}
            </ticket>
            """;

        return ModelResponseParser.ParseTriage(
            await CompleteAsync(AssistPrompts.TriagePromptV1, text, AssistSchemas.Triage, TriageMaxTokens, cancellationToken));
    }

    public async Task<AssistSummary> SummarizeAsync(TicketDetail ticket, CancellationToken cancellationToken) =>
        ModelResponseParser.ParseSummary(
            await CompleteAsync(AssistPrompts.SummaryPromptV1, Describe(ticket), AssistSchemas.Summary, SummaryMaxTokens, cancellationToken));

    public async Task<AssistReplyDraft> DraftReplyAsync(TicketDetail ticket, CancellationToken cancellationToken)
    {
        var reply = ModelResponseParser.ParseReply(
            await CompleteAsync(AssistPrompts.ReplyPromptV1, Describe(ticket), AssistSchemas.Reply, ReplyMaxTokens, cancellationToken));

        var firstName = ticket.CustomerName?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";

        return reply with { Draft = reply.Draft.Replace(PiiRedactor.CustomerPlaceholder, firstName, StringComparison.Ordinal) };
    }

    private async Task<string> CompleteAsync(
        string system, string ticketText, IReadOnlyDictionary<string, System.Text.Json.JsonElement> schema, int maxTokens, CancellationToken cancellationToken)
    {
        var message = await client.Beta.Messages.Create(
            new MessageCreateParams
            {
                Model = options.Value.Model,
                MaxTokens = maxTokens,
                System = system,
                Messages = [new BetaUserMessageParam { Content = ticketText }],
                OutputConfig = new() { Effort = Effort.Low, Format = new BetaJsonOutputFormat { Schema = schema } },
                Betas = ["server-side-fallback-2026-07-01"],
                Fallbacks = new Default(),
            },
            cancellationToken);

        var stopReason = message.StopReason?.Raw();
        if (stopReason is "refusal" or "max_tokens")
        {
            logger.LogWarning("The model stopped with {StopReason}; using the rules assistant", stopReason);
            throw new AssistRefusedException(stopReason);
        }

        foreach (var block in message.Content)
        {
            if (block.TryPickText(out var text))
            {
                return text.Text;
            }
        }

        throw new AssistResponseException("The response had no text block.");
    }

    private static string Describe(TicketDetail ticket)
    {
        var customer = ticket.CustomerName;
        var text = new StringBuilder()
            .AppendLine("<ticket>")
            .AppendLine(CultureInfo.InvariantCulture, $"Customer: {PiiRedactor.CustomerPlaceholder}")
            .AppendLine(CultureInfo.InvariantCulture, $"Title: {PiiRedactor.Redact(ticket.Title, customer)}")
            .AppendLine(CultureInfo.InvariantCulture, $"Status: {ticket.Status}; priority: {ticket.Priority}; category: {ticket.Category}")
            .AppendLine(CultureInfo.InvariantCulture, $"Description: {PiiRedactor.Redact(ticket.Description, customer)}");

        foreach (var comment in ticket.Comments.TakeLast(CommentsSent))
        {
            var author = string.Equals(comment.Author, customer, StringComparison.OrdinalIgnoreCase) ? "customer" : "agent";
            text.AppendLine(CultureInfo.InvariantCulture, $"Comment from {author}: {PiiRedactor.Redact(comment.Body, customer)}");
        }

        return text.AppendLine("</ticket>").ToString();
    }
}
