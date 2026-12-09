namespace SupportDesk.Application.Common;

public sealed record Error(string Code, string Message, IReadOnlyDictionary<string, string[]>? Details = null)
{
    public static Error Validation(IReadOnlyDictionary<string, string[]> details) =>
        new(ErrorCodes.ValidationFailed, "One or more validation errors occurred.", details);

    public static Error TicketNotFound(int ticketId) =>
        new(ErrorCodes.TicketNotFound, $"Ticket {ticketId} was not found.");

    public static Error CommentNotFound(int commentId) =>
        new(ErrorCodes.CommentNotFound, $"Comment {commentId} was not found.");

    public static Error VersionConflict(int ticketId) =>
        new(ErrorCodes.TicketVersionConflict, $"Ticket {ticketId} was changed by someone else. Reload it and try again.");
}
