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
    public async Task Summary_reports_the_thread_instead_of_repeating_the_description()
    {
        var ticket = Detail(
            "The export fails. It started after the release.",
            [
                Comment("Priya Nair", "Any update on this?"),
                Comment("Ana Souza", "We reproduced it. A fix is coming."),
            ]) with { Assignee = "Ana Souza" };

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.Equal("Priya Nair reported it; 2 messages since. Ana Souza wrote last: We reproduced it.", summary.Summary);
        Assert.Equal(AssistSource.Rules, summary.Source);
    }

    [Fact]
    public async Task Summary_counts_customer_follow_ups_that_nobody_answered()
    {
        var ticket = Detail("The export fails.", [Comment("Priya Nair", "Any update?"), Comment("Priya Nair", "Still broken.")]);

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.Equal("Priya Nair reported it and has followed up twice without an answer.", summary.Summary);
        Assert.StartsWith("Assign an owner first. Reply to Priya, who is still waiting for a first answer.", summary.NextStep, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Summary_mentions_a_breached_sla_while_the_ticket_is_open()
    {
        var ticket = Detail("The export fails.", []) with { SlaState = SlaState.Breached };

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.Equal("Priya Nair reported it and nobody has replied yet. The SLA is breached.", summary.Summary);
    }

    [Fact]
    public async Task Summary_asks_for_an_owner_when_the_ticket_is_unassigned()
    {
        var summary = await _assistant.SummarizeAsync(Detail("The export fails.", []), CancellationToken.None);

        Assert.StartsWith("Assign an owner first.", summary.NextStep, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Next_step_follows_up_on_a_fix_instead_of_restarting_the_investigation()
    {
        var ticket = Detail(
            "The export fails.",
            [Comment("Ana Souza", "Engineering found the cause and a fix is being tested. I will update you as soon as it is deployed.")])
            with { Assignee = "Ana Souza", Status = TicketStatus.InProgress };

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.Equal("Tell Priya when the fix is deployed and ask them to confirm, then resolve the ticket.", summary.NextStep);
    }

    [Fact]
    public async Task Next_step_answers_a_customer_who_wrote_last()
    {
        var ticket = Detail(
            "The export fails.",
            [Comment("Ana Souza", "Thanks, I can reproduce it now."), Comment("priya@example.com", "Any update on this?")])
            with { Assignee = "Ana Souza", CustomerName = null };

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.Equal("Answer the question in priya@example.com's latest message and say where things stand.", summary.NextStep);
    }

    [Fact]
    public async Task Next_step_waits_for_the_customer_after_the_agent_asked_a_question()
    {
        var ticket = Detail("The export fails.", [Comment("Ana Souza", "Could you send the time it happened?")]) with { Assignee = "Ana Souza" };

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.StartsWith("Waiting on Priya's answer", summary.NextStep, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Confirmed, it works for me now. Thanks!", "The fix was confirmed by Priya. Close the ticket.")]
    [InlineData("It is not fixed, the export still fails.", "Priya replied after the resolution. Read the reply, then close the ticket or reopen it.")]
    public async Task Next_step_on_a_resolved_ticket_reads_the_customer_reply(string reply, string expected)
    {
        var ticket = Detail("The export fails.", [Comment("Ana Souza", "The fix is live."), Comment("Priya Nair", reply)])
            with { Assignee = "Ana Souza", Status = TicketStatus.Resolved };

        var summary = await _assistant.SummarizeAsync(ticket, CancellationToken.None);

        Assert.Equal(expected, summary.NextStep);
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
            1001, "Export fails", description, "Priya Nair", "priya@example.com", TicketStatus.Open, TicketPriority.Medium, TicketCategory.Technical,
            null, DateTime.UtcNow, DateTime.UtcNow, null, DateTime.UtcNow.AddHours(24), SlaState.OnTrack, 1, comments.Count, comments, []);

    private static CommentView Comment(string author, string body) => new(1, 1001, author, body, DateTime.UtcNow);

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
}
