using System.Text.RegularExpressions;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Infrastructure.Assist;

// Deterministic keyword rules: the fallback when no model is configured or the model call fails.
public sealed partial class RulesAssistant : IAssistant
{
    private const int SummaryLimit = 240;

    private static readonly char[] ClauseBreaks = ['.', '!', '?', ';', ':', ',', '\n'];

    public Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken)
    {
        // The newline keeps a negation at the end of the title from reaching into the description.
        var text = Normalize($"{request.Title}\n{request.Description}");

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
            var update = FirstSentence(latest.Body);

            // A customer who pastes the description into a comment would otherwise be quoted twice.
            if (!string.Equals(update, summary, StringComparison.OrdinalIgnoreCase))
            {
                summary += $" Latest update from {latest.Author}: {update}";
            }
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
        var urgency = ticket.Priority == TicketPriority.High ? " We will treat this as high priority." : string.Empty;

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

        var crashHits = Matches(CrashWords(), text);

        foreach (var (category, pattern) in rules)
        {
            // Wording like "would be great if this crash were fixed" describes a defect, not a new feature.
            if (category == TicketCategory.FeatureRequest && crashHits.Count > 0)
            {
                continue;
            }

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

    // Drafts are written before anyone has done the work, so every step is a promise, never a report.
    private static string ReplyStep(TicketCategory category) => category switch
    {
        TicketCategory.Billing => "We'll review the invoice and payment history on your account and confirm the correct amount.",
        TicketCategory.Account => "We'll check your account and access settings and let you know once it is sorted out.",
        TicketCategory.Technical => "We'll try to reproduce the problem with the details you shared and update you when our engineers have findings.",
        TicketCategory.FeatureRequest => "We'll share your suggestion with our product team for consideration.",
        _ => "We'll look into your question and come back to you with an answer.",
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

    // Matches that the customer negates ("no outage", "not urgent") are not signals.
    private static List<string> Matches(Regex pattern, string text) =>
        pattern.Matches(text)
            .Where(m => !IsNegated(text, m.Index))
            .Select(m => m.Value.ToLowerInvariant())
            .Distinct()
            .Take(3)
            .ToList();

    // Looks at the three words before the match, within the same clause.
    private static bool IsNegated(string text, int index)
    {
        if (index == 0)
        {
            return false;
        }

        var clauseStart = text.LastIndexOfAny(ClauseBreaks, index - 1) + 1;
        var words = text[clauseStart..index].Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return words.TakeLast(3).Any(word =>
            word.ToLowerInvariant() is "no" or "not" or "never" or "without" or "nothing"
            || word.EndsWith("n't", StringComparison.OrdinalIgnoreCase));
    }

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

    [GeneratedRegex(@"\b(errors?|bugs?|crash\w*|exception)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CrashWords();

    [GeneratedRegex(@"[!?]*!{2,}")]
    private static partial Regex ExclamationRun();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[.!?](?=\s|$)")]
    private static partial Regex SentenceEnd();
}
