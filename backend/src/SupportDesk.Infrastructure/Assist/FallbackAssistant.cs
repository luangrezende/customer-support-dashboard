using System.Text.Json;
using Anthropic.Exceptions;
using Microsoft.Extensions.Logging;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Infrastructure.Assist;

// Only provider-side failures fall back, including the model call running past its deadline. A request cancelled
// by the caller, or a bug in this code, must not be hidden behind a plausible-looking rules answer.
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

            // The caller may have given up while the failure was being handled.
            cancellationToken.ThrowIfCancellationRequested();

            return await useFallback();
        }
    }

    // An OperationCanceledException counts as a provider failure only when the caller did not cancel: then it
    // is the model call's own deadline (or the HTTP timeout) firing.
    private static bool IsProviderFailure(Exception exception, CancellationToken cancellationToken) =>
        !cancellationToken.IsCancellationRequested
        && exception is AssistResponseException
            or AssistIncompleteResponseException
            or JsonException
            or HttpRequestException
            or TimeoutException
            or OperationCanceledException
            or AnthropicApiException
            or AnthropicServiceException
            or Anthropic4xxException
            or Anthropic5xxException
            or AnthropicRateLimitException
            or AnthropicSseException;
}
