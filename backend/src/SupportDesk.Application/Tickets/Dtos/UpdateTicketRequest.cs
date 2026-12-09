using SupportDesk.Application.Common;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

// An absent member leaves the field unchanged. Only assignee accepts an explicit null, which unassigns the
// ticket; every other member must hold a real value when present.
public sealed record UpdateTicketRequest(
    int? Version,
    Optional<string?> Title,
    Optional<string?> Description,
    Optional<string?> CustomerName,
    Optional<string?> CustomerEmail,
    Optional<TicketStatus?> Status,
    Optional<TicketPriority?> Priority,
    Optional<TicketCategory?> Category,
    Optional<string?> Assignee);
