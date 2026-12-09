using SupportDesk.Application.Assist;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Persistence;
using SupportDesk.Tests.Support;

namespace SupportDesk.Tests.Assist;

public sealed class AssistServiceTests : IDisposable
{
    private readonly TestEnvironment _env = new();

    public void Dispose() => _env.Dispose();

    [Theory]
    [InlineData(null, "The export spins forever.")]
    [InlineData("Export fails", null)]
    public async Task A_missing_title_or_description_reaches_the_assistant_as_empty_text(string? title, string? description)
    {
        var assistant = new RecordingAssistant();
        var service = new AssistService(new TicketRepository(_env.Db), assistant, _env.Clock, new TriageRequestValidator());

        var result = await service.TriageAsync(new TriageRequest(title!, description!), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(assistant.Received);
        Assert.Equal(title ?? string.Empty, assistant.Received.Title);
        Assert.Equal(description ?? string.Empty, assistant.Received.Description);
    }

    private sealed class RecordingAssistant : IAssistant
    {
        public TriageRequest? Received { get; private set; }

        public Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken)
        {
            Received = request;

            return Task.FromResult(new TriageSuggestion(
                TicketPriority.Medium, TicketCategory.General, Sentiment.Calm, "ok", AssistSource.Rules));
        }

        public Task<AssistSummary> SummarizeAsync(TicketDetail ticket, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<AssistReplyDraft> DraftReplyAsync(TicketDetail ticket, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
