using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SupportDesk.Infrastructure.Persistence;

// SQLite hands DateTime values back with Kind=Unspecified; every stored value is UTC, so restore the kind.
public sealed class UtcDateTimeConverter()
    : ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
