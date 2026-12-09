namespace SupportDesk.Application.Common;

public sealed record Error(
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? Details = null,
    IReadOnlyDictionary<string, object>? Extensions = null)
{
    public static Error Validation(IReadOnlyDictionary<string, string[]> details) =>
        new(ErrorCodes.ValidationFailed, "One or more validation errors occurred.", details);

    public static Error UnknownActor() =>
        new(ErrorCodes.UnknownActor, "The X-Actor header must name the Support Manager or a member of the support team.");

    public static Error TicketNotFound(int ticketId) =>
        new(ErrorCodes.TicketNotFound, $"Ticket {ticketId} was not found.");

    public static Error CommentNotFound(int commentId) =>
        new(ErrorCodes.CommentNotFound, $"Comment {commentId} was not found.");

    public static Error VersionConflict(int ticketId, int currentVersion) =>
        new(
            ErrorCodes.TicketVersionConflict,
            $"Ticket {ticketId} was changed by someone else. Reload it and try again.",
            Extensions: new Dictionary<string, object> { ["currentVersion"] = currentVersion });

    public static Error BulkConflict(IReadOnlyList<int> ticketIds) =>
        new(
            ErrorCodes.TicketVersionConflict,
            "Some tickets were changed by someone else. Nothing was updated.",
            Extensions: new Dictionary<string, object> { ["conflicts"] = ticketIds });

    public static Error BulkMissing(IReadOnlyList<int> ticketIds) =>
        new(
            ErrorCodes.TicketNotFound,
            "Some tickets were not found. Nothing was updated.",
            Extensions: new Dictionary<string, object> { ["missing"] = ticketIds });
}
