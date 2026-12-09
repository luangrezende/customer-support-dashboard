using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Assist;

public interface IAssistant
{
    Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken);

    Task<AssistSummary> SummarizeAsync(TicketDetail ticket, CancellationToken cancellationToken);

    Task<AssistReplyDraft> DraftReplyAsync(TicketDetail ticket, CancellationToken cancellationToken);
}
