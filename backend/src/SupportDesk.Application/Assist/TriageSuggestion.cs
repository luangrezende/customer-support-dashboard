using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Assist;

public sealed record TriageSuggestion(
    TicketPriority Priority,
    TicketCategory Category,
    Sentiment Sentiment,
    string Rationale,
    AssistSource Source);
