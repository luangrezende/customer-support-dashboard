namespace SupportDesk.Application.Common;

// Raised by persistence when a row changed between it being read and saved; the version check in the
// services covers the common case, this covers the race that remains.
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("The ticket was changed by someone else.", innerException);
