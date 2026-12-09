namespace SupportDesk.Application.Common;

// Raised by persistence when a row changed between being read and saved. The version checks in the services
// catch the common case up front; this covers the race that remains. CurrentVersion is null when the
// ticket no longer exists.
public sealed class ConcurrencyConflictException(IReadOnlyList<int> ticketIds, int? currentVersion, Exception innerException)
    : Exception("A ticket was changed by someone else.", innerException)
{
    public IReadOnlyList<int> TicketIds { get; } = ticketIds;

    public int? CurrentVersion { get; } = currentVersion;
}
