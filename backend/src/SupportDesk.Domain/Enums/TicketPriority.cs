namespace SupportDesk.Domain.Enums;

// Numeric values follow the business order because they are stored as integers and sorted by the database.
public enum TicketPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
}
