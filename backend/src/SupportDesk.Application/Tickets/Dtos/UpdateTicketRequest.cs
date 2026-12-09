using SupportDesk.Application.Common;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets.Dtos;

// An absent member leaves the field unchanged. Assignee, customerName and customerEmail accept an explicit null,
// which clears them (a ticket must keep at least one of name or email); every other member must hold a real value.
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
