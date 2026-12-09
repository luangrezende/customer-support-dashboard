namespace SupportDesk.Infrastructure.Assist;

// The model answered, but not with something the product can use.
internal sealed class AssistResponseException(string message) : Exception(message);
