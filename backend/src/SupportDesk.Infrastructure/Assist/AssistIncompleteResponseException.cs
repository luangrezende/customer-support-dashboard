namespace SupportDesk.Infrastructure.Assist;

// The model declined to answer or ran out of tokens, so there is nothing to parse.
internal sealed class AssistRefusedException(string stopReason) : Exception($"The model stopped with '{stopReason}'.");
