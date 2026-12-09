namespace SupportDesk.Application.Tickets;

internal sealed record FieldChange(string Field, string? From, string? To);
