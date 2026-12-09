namespace SupportDesk.Domain.Enums;

// Numeric values follow the business order because they are stored as integers and sorted by the database.
public enum TicketStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2,
    Closed = 3,
}
