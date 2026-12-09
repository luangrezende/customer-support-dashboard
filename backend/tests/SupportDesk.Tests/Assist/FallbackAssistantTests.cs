using Microsoft.Extensions.Logging.Abstractions;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Infrastructure.Assist;

namespace SupportDesk.Tests.Assist;

public sealed class FallbackAssistantTests
{
    private static readonly TriageRequest Request = new("Cannot log in", "Locked out");

    [Fact]
    public async Task A_provider_failure_is_answered_by_the_rules()
    {
        var assistant = Create(new ThrowingAssistant(new HttpRequestException("boom")));

        var result = await assistant.TriageAsync(Request, CancellationToken.None);

        Assert.Equal(AssistSource.Rules, result.Source);
    }

    [Fact]
    public async Task An_unusable_model_answer_is_answered_by_the_rules()
    {
        var assistant = Create(new ThrowingAssistant(new AssistResponseException("wrong enum")));

        Assert.Equal(AssistSource.Rules, (await assistant.TriageAsync(Request, CancellationToken.None)).Source);
    }

    [Fact]
    public async Task The_primary_answer_is_used_when_it_succeeds()
    {
        var assistant = Create(new RulesAssistantAsModel());

        Assert.Equal(AssistSource.Model, (await assistant.TriageAsync(Request, CancellationToken.None)).Source);
    }

    [Fact]
    public async Task Cancellation_by_the_caller_propagates()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var assistant = Create(new ThrowingAssistant(new TaskCanceledException()));

        await Assert.ThrowsAsync<TaskCanceledException>(() => assistant.TriageAsync(Request, cancellation.Token));
    }

    [Fact]
    public async Task Programming_errors_are_not_hidden_by_the_fallback()
    {
        var assistant = Create(new ThrowingAssistant(new InvalidOperationException("bug")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => assistant.TriageAsync(Request, CancellationToken.None));
    }

    private static FallbackAssistant Create(IAssistant primary) =>
        new(primary, new RulesAssistant(), NullLogger<FallbackAssistant>.Instance);

    private sealed class ThrowingAssistant(Exception exception) : IAssistant
    {
        public Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken) => throw exception;

        public Task<AssistSummary> SummarizeAsync(TicketDetail ticket, CancellationToken cancellationToken) => throw exception;

        public Task<AssistReplyDraft> DraftReplyAsync(TicketDetail ticket, CancellationToken cancellationToken) => throw exception;
    }

    private sealed class RulesAssistantAsModel : IAssistant
    {
        public async Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken) =>
            (await new RulesAssistant().TriageAsync(request, cancellationToken)) with { Source = AssistSource.Model };

        public Task<AssistSummary> SummarizeAsync(TicketDetail ticket, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<AssistReplyDraft> DraftReplyAsync(TicketDetail ticket, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
