using System.Text.Json;
using Microsoft.Extensions.Logging;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Infrastructure.Assist;

// Only provider-side failures fall back. A cancelled request, or a bug in this code, must not be hidden
// behind a plausible-looking rules answer.
public sealed class FallbackAssistant(IAssistant primary, IAssistant fallback, ILogger<FallbackAssistant> logger) : IAssistant
{
    public Task<TriageSuggestion> TriageAsync(TriageRequest request, CancellationToken cancellationToken) =>
        RunAsync(
            "triage",
            () => primary.TriageAsync(request, cancellationToken),
            () => fallback.TriageAsync(request, cancellationToken),
            cancellationToken);

    public Task<AssistSummary> SummarizeAsync(TicketDetail ticket, CancellationToken cancellationToken) =>
        RunAsync(
            "summary",
            () => primary.SummarizeAsync(ticket, cancellationToken),
            () => fallback.SummarizeAsync(ticket, cancellationToken),
            cancellationToken);

    public Task<AssistReplyDraft> DraftReplyAsync(TicketDetail ticket, CancellationToken cancellationToken) =>
        RunAsync(
            "reply",
            () => primary.DraftReplyAsync(ticket, cancellationToken),
            () => fallback.DraftReplyAsync(ticket, cancellationToken),
            cancellationToken);

    private async Task<T> RunAsync<T>(string operation, Func<Task<T>> usePrimary, Func<Task<T>> useFallback, CancellationToken cancellationToken)
    {
        try
        {
            return await usePrimary();
        }
        catch (Exception exception) when (IsProviderFailure(exception, cancellationToken))
        {
            // The type is logged, never the message: provider errors can echo parts of the request.
            logger.LogWarning("Assist {Operation} fell back to rules after {FailureType}", operation, exception.GetType().Name);
            return await useFallback();
        }
    }

    private static bool IsProviderFailure(Exception exception, CancellationToken cancellationToken) =>
        !cancellationToken.IsCancellationRequested
        && (exception is AssistResponseException or JsonException or HttpRequestException or TimeoutException
            or TaskCanceledException or AssistRefusedException
            || exception.GetType().Namespace?.StartsWith("Anthropic", StringComparison.Ordinal) == true);
}
