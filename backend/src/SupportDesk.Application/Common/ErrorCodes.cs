namespace SupportDesk.Application.Common;

public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string UnknownActor = "UNKNOWN_ACTOR";
    public const string TicketNotFound = "TICKET_NOT_FOUND";
    public const string CommentNotFound = "COMMENT_NOT_FOUND";
    public const string TicketVersionConflict = "TICKET_VERSION_CONFLICT";
    public const string RateLimited = "RATE_LIMITED";
    public const string InternalError = "INTERNAL_ERROR";
    public const string NotFound = "NOT_FOUND";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";
    public const string PayloadTooLarge = "PAYLOAD_TOO_LARGE";
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";
}
