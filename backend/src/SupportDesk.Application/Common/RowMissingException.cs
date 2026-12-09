namespace SupportDesk.Application.Common;

public enum MissingRow
{
    Ticket,
    Comment,
}

// Raised by persistence when a save depended on a row that another request removed first: a comment that was
// already deleted, or a ticket that was deleted while a comment was being added to it.
public sealed class RowMissingException(MissingRow row, Exception innerException)
    : Exception($"A {row.ToString().ToLowerInvariant()} was removed by someone else.", innerException)
{
    public MissingRow Row { get; } = row;
}
