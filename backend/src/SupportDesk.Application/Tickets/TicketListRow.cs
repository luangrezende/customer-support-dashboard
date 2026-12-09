using SupportDesk.Domain.Entities;

namespace SupportDesk.Application.Tickets;

public sealed record TicketListRow(Ticket Ticket, int CommentCount);
