using SupportDesk.Application.Common;

namespace SupportDesk.Application.Assist;

public interface IAssistService
{
    Task<Result<TriageSuggestion>> TriageAsync(TriageRequest request, CancellationToken cancellationToken);

    Task<Result<AssistSummary>> SummarizeAsync(int ticketId, CancellationToken cancellationToken);

    Task<Result<AssistReplyDraft>> DraftReplyAsync(int ticketId, CancellationToken cancellationToken);
}
