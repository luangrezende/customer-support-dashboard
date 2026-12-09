using SupportDesk.Application.Comments;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Sla;

namespace SupportDesk.Application.Tickets;

internal static class TicketMapper
{
    public static TicketSummary ToSummary(this Ticket ticket, int commentCount, DateTime now) =>
        ticket.ToRow(commentCount).ToSummary(now);

    public static TicketSummary ToSummary(this TicketListRow row, DateTime now) =>
        new(
            row.Id,
            row.Title,
            row.CustomerName,
            row.CustomerEmail,
            row.Status,
            row.Priority,
            row.Category,
            row.Assignee,
            row.CreatedAt,
            row.UpdatedAt,
            row.ResolvedAt,
            row.DueAt,
            SlaPolicy.Evaluate(row.CreatedAt, row.DueAt, row.ResolvedAt, now),
            row.Version,
            row.CommentCount);

    private static TicketListRow ToRow(this Ticket ticket, int commentCount) =>
        new(
            ticket.Id,
            ticket.Title,
            ticket.CustomerName,
            ticket.CustomerEmail,
            ticket.Status,
            ticket.Priority,
            ticket.Category,
            ticket.Assignee,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.ResolvedAt,
            ticket.DueAt,
            ticket.Version,
            commentCount);

    // Expects the comments and events to be loaded.
    public static TicketDetail ToDetail(this Ticket ticket, DateTime now) =>
        new(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.CustomerName,
            ticket.CustomerEmail,
            ticket.Status,
            ticket.Priority,
            ticket.Category,
            ticket.Assignee,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.ResolvedAt,
            ticket.DueAt,
            ticket.GetSlaState(now),
            ticket.Version,
            ticket.Comments.Count,
            ticket.Comments.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id).Select(c => c.ToView()).ToList(),
            ticket.Events.OrderByDescending(e => e.At).ThenByDescending(e => e.Id).Select(ToView).ToList());

    private static TicketEventView ToView(TicketEvent e) =>
        new(e.Id, e.TicketId, e.At, e.Actor, e.Kind, e.Field, e.From, e.To);
}
