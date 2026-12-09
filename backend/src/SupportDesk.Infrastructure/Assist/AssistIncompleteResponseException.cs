namespace SupportDesk.Infrastructure.Assist;

// The model refused or ran out of tokens, so there is no complete answer to parse.
internal sealed class AssistIncompleteResponseException(string stopReason)
    : Exception($"The model stopped with '{stopReason}'.");
