using System.Text.RegularExpressions;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Infrastructure.Assist;

// Deterministic keyword rules: the fallback when no model is configured or the model call fails.
public sealed partial class RulesAssistant : IAssistant
{
    private const int SummaryLimit = 240;

    public Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken)
    {
        var text = Normalize($"{request.Title} {request.Description}");

        var urgency = Matches(Urgency(), text);
        var frustration = Matches(Frustration(), text);
        var worry = Matches(Worry(), text);
        var (category, categoryHits) = Categorize(text);

        var priority = urgency.Count > 0 ? TicketPriority.High
            : category == TicketCategory.FeatureRequest || Matches(LowKey(), text).Count > 0 ? TicketPriority.Low
            : TicketPriority.Medium;

        var sentiment = frustration.Count > 0 || ExclamationRun().IsMatch(text) ? Sentiment.Frustrated
            : worry.Count > 0 || priority == TicketPriority.High ? Sentiment.Concerned
            : Sentiment.Calm;

        var rationale = string.Join(' ', [
            priority switch
            {
                TicketPriority.High => $"Urgent wording ({Quote(urgency)}) suggests High priority.",
                TicketPriority.Low => "It reads as a request or a question rather than a blocker, so Low priority is enough.",
                _ => "No urgency signals were found, so Medium is a sensible default.",
            },
            categoryHits.Count > 0
                ? $"Mentions of {Quote(categoryHits)} point to {category}."
                : "No category keywords were found, so it is treated as General.",
            sentiment switch
            {
                Sentiment.Frustrated => "The customer sounds frustrated.",
                Sentiment.Concerned => "The customer sounds concerned.",
                _ => "The tone is calm.",
            },
        ]);

        return Task.FromResult(new TriageSuggestion(priority, category, sentiment, rationale, AssistSource.Rules));
    }

    public Task<AssistSummary> SummarizeAsync(TicketDetail ticket, CancellationToken cancellationToken)
    {
        var summary = FirstSentence(ticket.Description);
        if (ticket.Comments.Count > 0)
        {
            var latest = ticket.Comments[^1];
            summary += $" Latest update from {latest.Author}: {FirstSentence(latest.Body)}";
        }

        var nextStep = NextStep(ticket);
        if (ticket.Status is TicketStatus.Open or TicketStatus.InProgress && ticket.Assignee is null)
        {
            nextStep += " Assign an owner first.";
        }

        return Task.FromResult(new AssistSummary(summary, nextStep, AssistSource.Rules));
    }

    public Task<AssistReplyDraft> DraftReplyAsync(TicketDetail ticket, CancellationToken cancellationToken)
    {
        var greeting = FirstName(ticket.CustomerName) is { } name ? $"Hi {name}," : "Hello,";
        var urgency = ticket.Priority == TicketPriority.High ? " We are treating this as high priority." : string.Empty;

        var draft = $"""
            {greeting}

            Thanks for getting in touch about "{ticket.Title}". {ReplyStep(ticket.Category)}{urgency}

            If you have anything else that could help, such as screenshots or the exact time it happened, just reply to this message.

            Best regards,
            {ticket.Assignee ?? "The Support Team"}
            """;

        return Task.FromResult(new AssistReplyDraft(draft, AssistSource.Rules));
    }

    private static (TicketCategory Category, List<string> Hits) Categorize(string text)
    {
        (TicketCategory Category, Regex Pattern)[] rules =
        [
            (TicketCategory.FeatureRequest, FeatureWords()),
            (TicketCategory.Billing, BillingWords()),
            (TicketCategory.Account, AccountWords()),
            (TicketCategory.Technical, TechnicalWords()),
        ];

        foreach (var (category, pattern) in rules)
        {
            var hits = Matches(pattern, text);
            if (hits.Count > 0)
            {
                return (category, hits);
            }
        }

        return (TicketCategory.General, []);
    }

    private static string NextStep(TicketDetail ticket) => ticket.Status switch
    {
        TicketStatus.Resolved => "Confirm with the customer that the issue is resolved, then close the ticket.",
        TicketStatus.Closed => "No action needed. Reopen the ticket if the customer reports the issue again.",
        _ => ticket.Category switch
        {
            TicketCategory.Billing => "Check the invoice and payment history, then confirm the correct amount with the customer.",
            TicketCategory.Account => "Verify the customer's identity, then review their access and account settings.",
            TicketCategory.Technical => "Reproduce the problem with the details provided and ask for logs or screenshots if needed.",
            TicketCategory.FeatureRequest => "Log the request with the product team and tell the customer how it will be tracked.",
            _ => "Reply to the customer to confirm the details and agree on the next action.",
        },
    };

    private static string ReplyStep(TicketCategory category) => category switch
    {
        TicketCategory.Billing => "I am reviewing the invoice and payment history on your account and will confirm the correct amount shortly.",
        TicketCategory.Account => "I am checking your account and access settings and will let you know as soon as it is sorted out.",
        TicketCategory.Technical => "I am reproducing the problem with the details you shared and will update you as soon as our engineers have findings.",
        TicketCategory.FeatureRequest => "I have recorded your suggestion with the product team and will let you know if it gets planned.",
        _ => "I am looking into your question and will come back to you with an answer shortly.",
    };

    private static string? FirstName(string? customerName) =>
        customerName?.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();

    private static string FirstSentence(string text)
    {
        var flattened = Whitespace().Replace(text, " ").Trim();
        var sentence = SentenceEnd().Match(flattened) is { Success: true } end ? flattened[..(end.Index + 1)] : flattened;

        return sentence.Length <= SummaryLimit ? sentence : sentence[..(SummaryLimit - 1)].TrimEnd() + "…";
    }

    // Curly apostrophes would otherwise defeat patterns such as "can't".
    private static string Normalize(string text) => text.Replace('’', '\'');

    private static List<string> Matches(Regex pattern, string text) =>
        pattern.Matches(text).Select(m => m.Value.ToLowerInvariant()).Distinct().Take(3).ToList();

    private static string Quote(IEnumerable<string> words) => string.Join(", ", words.Select(w => $"'{w}'"));

    [GeneratedRegex(@"\b(outage|(is|are|was|went|goes) down|cannot (log|sign) ?in|can't (log|sign) ?in|unable to (log|sign) ?in|payment failed|urgent|asap|data loss|charged twice|double[- ]charged)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Urgency();

    [GeneratedRegex(@"\b(frustrat\w*|unacceptable|ridiculous|terrible|furious|angry|worst|third time|fed up|still not working)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Frustration();

    [GeneratedRegex(@"\b(worried|concern\w*|blocked|blocking|deadline|cannot|can't|unable|please help)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Worry();

    [GeneratedRegex(@"\b(question|how (do|can|should) (i|we)|wondering|curious|nice to have|when you get a chance)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LowKey();

    [GeneratedRegex(@"\b(would be great|feature request|it would help|please add|would love|wish (you|we|it)|nice to have|any plans)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FeatureWords();

    [GeneratedRegex(@"\b(billing|invoices?|refunds?|charged?|charges|payments?|subscription|receipt|vat|pricing|licen[cs]es?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BillingWords();

    [GeneratedRegex(@"\b(log ?in|sign ?in|passwords?|account|2fa|two-factor|locked|sso|permissions?|invite)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AccountWords();

    [GeneratedRegex(@"\b(errors?|bugs?|crash\w*|exception|not working|broken|fail\w*|time ?outs?|times out|slow|blank|outage|down)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TechnicalWords();

    [GeneratedRegex(@"[!?]*!{2,}")]
    private static partial Regex ExclamationRun();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[.!?](?=\s|$)")]
    private static partial Regex SentenceEnd();
}
