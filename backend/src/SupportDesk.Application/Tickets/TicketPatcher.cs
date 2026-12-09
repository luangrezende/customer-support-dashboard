using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Application.Tickets;

// Applies a partial update to a ticket and reports which fields actually changed, one entry per field.
// Values are assumed to have passed validation already, including CheckCustomerContact.
internal static class TicketPatcher
{
    private const int HistoryValueLimit = 200;

    // A ticket must keep a way to reach the customer. This needs the stored ticket, so it cannot live in the
    // request validator; call it before Apply so nothing is changed or recorded for a rejected request.
    public static Error? CheckCustomerContact(Ticket ticket, UpdateTicketRequest request)
    {
        if (!request.CustomerName.IsSet && !request.CustomerEmail.IsSet)
        {
            return null;
        }

        var name = request.CustomerName.IsSet ? request.CustomerName.Value?.Trim() : ticket.CustomerName;
        var email = request.CustomerEmail.IsSet ? request.CustomerEmail.Value?.Trim() : ticket.CustomerEmail;
        if (name is not null || email is not null)
        {
            return null;
        }

        const string message = "A ticket needs a customer name or a customer email; clear only one of them.";

        return Error.Validation(new Dictionary<string, string[]>
        {
            ["customerName"] = [message],
            ["customerEmail"] = [message],
        });
    }

    public static List<FieldChange> Apply(Ticket ticket, UpdateTicketRequest request, DateTime now)
    {
        var changes = new List<FieldChange>();

        if (request.Title is { IsSet: true, Value: { } rawTitle } && rawTitle.Trim() is var title && title != ticket.Title)
        {
            changes.Add(new("title", Shorten(ticket.Title), Shorten(title)));
            ticket.Title = title;
        }

        if (request.Description is { IsSet: true, Value: { } rawDescription }
            && rawDescription.Trim() is var description && description != ticket.Description)
        {
            changes.Add(new("description", Shorten(ticket.Description), Shorten(description)));
            ticket.Description = description;
        }

        // Absent keeps the value, an explicit null clears it.
        if (request.CustomerName.IsSet && request.CustomerName.Value?.Trim() is var name && name != ticket.CustomerName)
        {
            changes.Add(new("customerName", ticket.CustomerName, name));
            ticket.CustomerName = name;
        }

        if (request.CustomerEmail.IsSet && request.CustomerEmail.Value?.Trim() is var email && email != ticket.CustomerEmail)
        {
            changes.Add(new("customerEmail", ticket.CustomerEmail, email));
            ticket.CustomerEmail = email;
        }

        // Status goes before priority: whether the deadline may still move depends on the status the ticket
        // ends up in, so a request that resolves and reprioritizes behaves the same however it is written.
        if (request.Status is { IsSet: true, Value: { } status } && status != ticket.Status)
        {
            changes.Add(new("status", ticket.Status.ToString(), status.ToString()));
            ticket.SetStatus(status, now);
        }

        if (request.Priority is { IsSet: true, Value: { } priority } && priority != ticket.Priority)
        {
            changes.Add(new("priority", ticket.Priority.ToString(), priority.ToString()));
            ticket.SetPriority(priority);
        }

        if (request.Category is { IsSet: true, Value: { } category } && category != ticket.Category)
        {
            changes.Add(new("category", ticket.Category.ToString(), category.ToString()));
            ticket.Category = category;
        }

        if (request.Assignee.IsSet && request.Assignee.Value is var assignee && assignee != ticket.Assignee)
        {
            changes.Add(new("assignee", ticket.Assignee, assignee));
            ticket.Assignee = assignee;
        }

        return changes;
    }

    private static string Shorten(string value) =>
        value.Length <= HistoryValueLimit ? value : value[..(HistoryValueLimit - 1)] + "…";
}
