using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Application.Tickets;

// Applies a partial update to a ticket and reports which fields actually changed, one entry per field.
internal static class TicketPatcher
{
    private const int HistoryValueLimit = 200;

    public static List<FieldChange> Apply(Ticket ticket, UpdateTicketRequest request, DateTime now)
    {
        var changes = new List<FieldChange>();

        if (request.Title.TrimToNull() is { } title && title != ticket.Title)
        {
            changes.Add(new("title", Shorten(ticket.Title), Shorten(title)));
            ticket.Title = title;
        }

        if (request.Description.TrimToNull() is { } description && description != ticket.Description)
        {
            changes.Add(new("description", Shorten(ticket.Description), Shorten(description)));
            ticket.Description = description;
        }

        if (request.CustomerName is not null && request.CustomerName.TrimToNull() != ticket.CustomerName)
        {
            var name = request.CustomerName.TrimToNull();
            changes.Add(new("customerName", ticket.CustomerName, name));
            ticket.CustomerName = name;
        }

        if (request.CustomerEmail is not null && request.CustomerEmail.TrimToNull() != ticket.CustomerEmail)
        {
            var email = request.CustomerEmail.TrimToNull();
            changes.Add(new("customerEmail", ticket.CustomerEmail, email));
            ticket.CustomerEmail = email;
        }

        if (request.Status is { } status && status != ticket.Status)
        {
            changes.Add(new("status", ticket.Status.ToString(), status.ToString()));
            ticket.SetStatus(status, now);
        }

        if (request.Priority is { } priority && priority != ticket.Priority)
        {
            changes.Add(new("priority", ticket.Priority.ToString(), priority.ToString()));
            ticket.SetPriority(priority);
        }

        if (request.Category is { } category && category != ticket.Category)
        {
            changes.Add(new("category", ticket.Category.ToString(), category.ToString()));
            ticket.Category = category;
        }

        if (request.Assignee is not null && request.Assignee.TrimToNull() != ticket.Assignee)
        {
            var assignee = request.Assignee.TrimToNull();
            changes.Add(new("assignee", ticket.Assignee, assignee));
            ticket.Assignee = assignee;
        }

        return changes;
    }

    public static bool RemovesAllContactDetails(Ticket ticket, UpdateTicketRequest request)
    {
        var name = request.CustomerName is null ? ticket.CustomerName : request.CustomerName.TrimToNull();
        var email = request.CustomerEmail is null ? ticket.CustomerEmail : request.CustomerEmail.TrimToNull();
        return name is null && email is null;
    }

    private static string Shorten(string value) =>
        value.Length <= HistoryValueLimit ? value : value[..(HistoryValueLimit - 1)] + "…";
}
