using SupportDesk.Domain.Enums;

namespace SupportDesk.Domain.Entities;

public sealed class TicketEvent
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public DateTime At { get; set; }

    public required string Actor { get; set; }

    public TicketEventKind Kind { get; set; }

    public string? Field { get; set; }

    public string? From { get; set; }

    public string? To { get; set; }
}
