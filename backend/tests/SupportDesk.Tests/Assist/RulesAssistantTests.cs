using SupportDesk.Application.Assist;
using SupportDesk.Application.Comments;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Assist;

namespace SupportDesk.Tests.Assist;

public sealed class RulesAssistantTests
{
    private readonly RulesAssistant _assistant = new();

    // A fixed set of realistic tickets with the answer a support lead would give. Changing a keyword list
    // that breaks one of these is a deliberate decision, not a side effect.
    public static TheoryData<string, string, TicketCategory, TicketPriority> Tickets => new()
    {
        { "Cannot log in after password reset", "I reset my password twice and still cannot log in.", TicketCategory.Account, TicketPriority.High },
        { "Invoice shows wrong VAT rate", "Our November invoice applies 20% VAT but we are on reverse charge. Please re-issue it.", TicketCategory.Billing, TicketPriority.Medium },
        { "Dark mode", "It would be great to have a dark theme for night shifts.", TicketCategory.FeatureRequest, TicketPriority.Low },
        { "Charged twice for the Team plan", "We were charged twice for our Team plan on the 1st.", TicketCategory.Billing, TicketPriority.High },
        { "Report export times out", "Exporting a large report ends with an error after a minute.", TicketCategory.Technical, TicketPriority.Medium },
        { "Outage: workspace is down", "Nobody can open the workspace, we get a white page and a 503. This is urgent.", TicketCategory.Technical, TicketPriority.High },
        { "How do I add seats mid-cycle?", "We need more seats and have a question about pricing for the rest of the month.", TicketCategory.Billing, TicketPriority.Low },
        { "Payment failed but the card is valid", "The renewal payment failed three times with a valid card.", TicketCategory.Billing, TicketPriority.High },
        { "SSO redirects back to the login page", "Our Okta SSO users are sent back to the start after authenticating.", TicketCategory.Account, TicketPriority.Medium },
        { "Slack notifications", "Please add Slack notifications for new tickets.", TicketCategory.FeatureRequest, TicketPriority.Low },
        { "Account locked after too many attempts", "My account got locked after I mistyped the password.", TicketCategory.Account, TicketPriority.Medium },
        { "Mobile app closes on attachments", "The app crashes when opening PDF attachments on Android.", TicketCategory.Technical, TicketPriority.Medium },
        { "Where is the API key?", "Wondering where I can find the API key in the settings.", TicketCategory.General, TicketPriority.Low },
        { "Receipt for the October payment", "Could you send me a PDF receipt?", TicketCategory.Billing, TicketPriority.Medium },
        { "Error during sync", "We lost data after the sync, this is data loss and urgent.", TicketCategory.Technical, TicketPriority.High },
        { "Password reset email never arrives", "I requested a password reset five times and nothing arrives.", TicketCategory.Account, TicketPriority.Medium },
        { "Question about invoices", "There is no outage, just a question about invoices.", TicketCategory.Billing, TicketPriority.Low },
        { "Invoice copy needed", "Could you send the October invoice? Not urgent.", TicketCategory.Billing, TicketPriority.Medium },
        { "Reports look slow", "This is not an outage, the reports page just feels slow today.", TicketCategory.Technical, TicketPriority.Medium },
        { "Crash on export", "Would be great if this crash were fixed.", TicketCategory.Technical, TicketPriority.Medium },
        { "Bug in the editor", "It would help if you could fix this bug, the editor drops my text.", TicketCategory.Technical, TicketPriority.Medium },
        { "Is the service down?", "Everything is down and we cannot work. Urgent!", TicketCategory.Technical, TicketPriority.High },
    };

    [Theory]
    [MemberData(nameof(Tickets))]
    public async Task Triage_matches_the_expected_category_and_priority(
        string title, string description, TicketCategory category, TicketPriority priority)
    {
        var result = await _assistant.TriageAsync(new TriageRequest(title, description), CancellationToken.None);

        Assert.Equal(category, result.Category);
        Assert.Equal(priority, result.Priority);
        Assert.Equal(AssistSource.Rules, result.Source);
        Assert.NotEmpty(result.Rationale);
    }

    [Theory]
    [InlineData("Nothing works", "This is unacceptable!! Third time this month.", Sentiment.Frustrated)]
    [InlineData("Deadline", "I am worried about the deadline next week.", Sentiment.Concerned)]
    [InlineData("Small question", "Could you tell me where the settings are?", Sentiment.Calm)]
    public async Task Triage_reads_the_sentiment(string title, string description, Sentiment expected)
    {
        var result = await _assistant.TriageAsync(new TriageRequest(title, description), CancellationToken.None);

        Assert.Equal(expected, result.Sentiment);
    }

    [Fact]
    public async Task Summary_combines_the_first_sentence_with_the_latest_comment()
    {
        var ticket = Detail(
            "The export fails. It started after the release.",
            [new CommentView(1, 1, "Ana Souza", "We reproduced it. A fix is coming.", DateTime.UtcNow)]);

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.StartsWith("The export fails.", summary.Summary, StringComparison.Ordinal);
        Assert.Contains("Latest update from Ana Souza: We reproduced it.", summary.Summary, StringComparison.Ordinal);
        Assert.DoesNotContain("started after", summary.Summary, StringComparison.Ordinal);
        Assert.Equal(AssistSource.Rules, summary.Source);
    }

    [Fact]
    public async Task Summary_asks_for_an_owner_when_the_ticket_is_unassigned()
    {
        var summary = await _assistant.SummarizeAsync(Detail("The export fails.", []), CancellationToken.None);

        Assert.Contains("Assign an owner", summary.NextStep, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reply_greets_the_customer_by_first_name_and_signs_as_the_assignee()
    {
        var ticket = Detail("The export fails.", []) with { CustomerName = "Priya Nair", Assignee = "Ben Carter" };

        var reply = await _assistant.DraftReplyAsync(ticket, CancellationToken.None);

        Assert.StartsWith("Hi Priya,", reply.Draft, StringComparison.Ordinal);
        Assert.EndsWith("Ben Carter", reply.Draft, StringComparison.Ordinal);
        Assert.Equal(AssistSource.Rules, reply.Source);
    }

    private static TicketDetail Detail(string description, IReadOnlyList<CommentView> comments) =>
        new(
            1001, "Export fails", description, null, null, TicketStatus.Open, TicketPriority.Medium, TicketCategory.Technical,
            null, DateTime.UtcNow, DateTime.UtcNow, null, DateTime.UtcNow.AddHours(24), SlaState.OnTrack, 1, comments.Count, comments, []);

    [Theory]
    [InlineData(TicketCategory.Billing)]
    [InlineData(TicketCategory.Account)]
    [InlineData(TicketCategory.Technical)]
    [InlineData(TicketCategory.FeatureRequest)]
    [InlineData(TicketCategory.General)]
    public async Task Reply_drafts_promise_work_instead_of_claiming_it_is_done(TicketCategory category)
    {
        var ticket = Detail("The export fails.", []) with { Category = category, Priority = TicketPriority.High };

        var reply = await _assistant.DraftReplyAsync(ticket, CancellationToken.None);

        Assert.Contains("We'll", reply.Draft, StringComparison.Ordinal);
        Assert.DoesNotContain("I have", reply.Draft, StringComparison.Ordinal);
        Assert.DoesNotContain("I am ", reply.Draft, StringComparison.Ordinal);
        Assert.DoesNotContain("We are ", reply.Draft, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_feature_request_reply_does_not_say_the_suggestion_was_recorded()
    {
        var ticket = Detail("Dark mode.", []) with { Category = TicketCategory.FeatureRequest };

        var reply = await _assistant.DraftReplyAsync(ticket, CancellationToken.None);

        Assert.Contains("We'll share your suggestion with our product team for consideration.", reply.Draft, StringComparison.Ordinal);
        Assert.DoesNotContain("recorded", reply.Draft, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Summary_does_not_quote_a_comment_that_repeats_the_description()
    {
        var ticket = Detail(
            "The export fails.",
            [new CommentView(1, 1, "Priya Nair", "The export fails. Still the same.", DateTime.UtcNow)]);

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.Equal("The export fails.", summary.Summary);
    }

    [Fact]
    public async Task Summary_mentions_the_latest_comment_once()
    {
        var ticket = Detail(
            "The export fails.",
            [
                new CommentView(1, 1, "Ana Souza", "We are checking.", DateTime.UtcNow),
                new CommentView(2, 1, "Ana Souza", "A fix is coming.", DateTime.UtcNow),
            ]);

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.Equal("The export fails. Latest update from Ana Souza: A fix is coming.", summary.Summary);
    }
}
