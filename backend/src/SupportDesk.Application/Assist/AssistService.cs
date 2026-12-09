using FluentValidation;
using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets;

namespace SupportDesk.Application.Assist;

public sealed class AssistService(
    ITicketRepository repository,
    IAssistant assistant,
    TimeProvider clock,
    IValidator<TriageRequest> triageValidator) : IAssistService
{
    public async Task<Result<TriageSuggestion>> TriageAsync(TriageRequest request, CancellationToken cancellationToken)
    {
        // JSON null gets past the non-nullable parameters; every assistant works with plain text.
        request = request with { Title = request.Title ?? string.Empty, Description = request.Description ?? string.Empty };

        if (await triageValidator.ValidateAsync(request, cancellationToken) is { IsValid: false } invalid)
        {
            return invalid.ToError();
        }

        return await assistant.TriageAsync(request, cancellationToken);
    }

    public async Task<Result<AssistSummary>> SummarizeAsync(int ticketId, CancellationToken cancellationToken)
    {
        var ticket = await repository.FindWithDetailsAsync(ticketId, cancellationToken);

        return ticket is null
            ? Error.TicketNotFound(ticketId)
            : await assistant.SummarizeAsync(ticket.ToDetail(Now()), cancellationToken);
    }

    public async Task<Result<AssistReplyDraft>> DraftReplyAsync(int ticketId, CancellationToken cancellationToken)
    {
        var ticket = await repository.FindWithDetailsAsync(ticketId, cancellationToken);

        return ticket is null
            ? Error.TicketNotFound(ticketId)
            : await assistant.DraftReplyAsync(ticket.ToDetail(Now()), cancellationToken);
    }

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
