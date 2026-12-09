using System.Linq.Expressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;
using SupportDesk.Domain.Sla;

namespace SupportDesk.Infrastructure.Persistence;

public sealed class TicketRepository(SupportDeskDbContext db) : ITicketRepository
{
    private const int TrendDays = 7;
    private const int ForeignKeyViolation = 787;

    public async Task<TicketSearchResult> SearchAsync(TicketQuery query, DateTime now, CancellationToken cancellationToken)
    {
        var filtered = Filter(db.Tickets.AsNoTracking(), query, now);

        var total = await filtered.CountAsync(cancellationToken);
        var rows = await Sort(filtered, query.Sort, query.Dir == SortDirection.Desc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TicketListRow(
                t.Id,
                t.Title,
                t.CustomerName,
                t.CustomerEmail,
                t.Status,
                t.Priority,
                t.Category,
                t.Assignee,
                t.CreatedAt,
                t.UpdatedAt,
                t.ResolvedAt,
                t.DueAt,
                t.Version,
                t.Comments.Count))
            .ToListAsync(cancellationToken);

        return new TicketSearchResult(rows, total);
    }

    public async Task<TicketOverview> GetOverviewAsync(
        DateTime now, IReadOnlyList<string> team, CancellationToken cancellationToken)
    {
        var todayStart = now.Date;
        var tickets = db.Tickets.AsNoTracking();
        var active = tickets.Where(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress);
        var atRisk = active.Where(SlaPolicy.Matching([SlaState.AtRisk], now));
        var breached = active.Where(SlaPolicy.Matching([SlaState.Breached], now));

        var open = await tickets.CountAsync(t => t.Status == TicketStatus.Open, cancellationToken);
        var inProgress = await tickets.CountAsync(t => t.Status == TicketStatus.InProgress, cancellationToken);
        var resolvedToday = await tickets.CountAsync(t => t.ResolvedAt >= todayStart, cancellationToken);
        var createdToday = await tickets.CountAsync(t => t.CreatedAt >= todayStart, cancellationToken);
        var unassigned = await active.CountAsync(t => t.Assignee == null, cancellationToken);
        var needsAttention = await active.CountAsync(SlaPolicy.NeedsAttention(now), cancellationToken);

        var byPriority = await active
            .GroupBy(t => t.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Priority, g => g.Count, cancellationToken);

        var activePerAssignee = await CountByAssigneeAsync(active, cancellationToken);
        var atRiskPerAssignee = await CountByAssigneeAsync(atRisk, cancellationToken);
        var breachedPerAssignee = await CountByAssigneeAsync(breached, cancellationToken);
        var workload = team
            .Select(name => WorkloadFor(name, name))
            .Append(WorkloadFor(null, TicketQuery.UnassignedFilter))
            .ToList();

        WorkloadRow WorkloadFor(string? assignee, string key) => new(
            assignee,
            activePerAssignee.GetValueOrDefault(key),
            atRiskPerAssignee.GetValueOrDefault(key),
            breachedPerAssignee.GetValueOrDefault(key));

        return new TicketOverview(
            open,
            inProgress,
            resolvedToday,
            createdToday,
            unassigned,
            await atRisk.CountAsync(cancellationToken),
            await breached.CountAsync(cancellationToken),
            needsAttention,
            new PriorityCounts(
                byPriority.GetValueOrDefault(TicketPriority.Low),
                byPriority.GetValueOrDefault(TicketPriority.Medium),
                byPriority.GetValueOrDefault(TicketPriority.High)),
            workload,
            await GetTrendAsync(todayStart, cancellationToken));
    }

    public Task<Ticket?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Tickets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<Ticket?> FindWithDetailsAsync(int id, CancellationToken cancellationToken) =>
        db.Tickets
            .Include(t => t.Comments)
            .Include(t => t.Events)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Ticket>> FindManyAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        await db.Tickets.Where(t => ids.Contains(t.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> CountCommentsAsync(
        IReadOnlyCollection<int> ticketIds, CancellationToken cancellationToken) =>
        await db.Comments
            .Where(c => ticketIds.Contains(c.TicketId))
            .GroupBy(c => c.TicketId)
            .Select(g => new { TicketId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.TicketId, g => g.Count, cancellationToken);

    public async Task<IReadOnlyList<Comment>?> GetCommentsAsync(int ticketId, CancellationToken cancellationToken)
    {
        if (!await db.Tickets.AnyAsync(t => t.Id == ticketId, cancellationToken))
        {
            return null;
        }

        return await db.Comments
            .AsNoTracking()
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Comment?> FindCommentAsync(int ticketId, int commentId, CancellationToken cancellationToken) =>
        db.Comments.FirstOrDefaultAsync(c => c.TicketId == ticketId && c.Id == commentId, cancellationToken);

    public void Add(Ticket ticket) => db.Tickets.Add(ticket);

    public void Remove(Ticket ticket) => db.Tickets.Remove(ticket);

    public void Remove(Comment comment) => db.Comments.Remove(comment);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            var conflicting = exception.Entries.Where(entry => entry.Entity is Ticket).ToList();
            if (conflicting.Count == 0 && exception.Entries.Any(entry => entry.Entity is Comment))
            {
                throw new RowMissingException(MissingRow.Comment, exception);
            }

            int? currentVersion = null;
            if (conflicting is [var only])
            {
                var stored = await only.GetDatabaseValuesAsync(cancellationToken);
                currentVersion = stored?.GetValue<int>(nameof(Ticket.Version));
            }

            var ids = conflicting.Select(entry => ((Ticket)entry.Entity).Id).ToList();
            throw new ConcurrencyConflictException(ids, currentVersion, exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteExtendedErrorCode: ForeignKeyViolation })
        {
            // Children are only ever inserted under a ticket that was loaded a moment earlier.
            throw new RowMissingException(MissingRow.Ticket, exception);
        }
    }

    private static async Task<Dictionary<string, int>> CountByAssigneeAsync(
        IQueryable<Ticket> tickets, CancellationToken cancellationToken) =>
        await tickets
            .GroupBy(t => t.Assignee ?? TicketQuery.UnassignedFilter)
            .Select(g => new { Assignee = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Assignee, g => g.Count, cancellationToken);

    private async Task<IReadOnlyList<TrendPoint>> GetTrendAsync(DateTime todayStart, CancellationToken cancellationToken)
    {
        var since = todayStart.AddDays(1 - TrendDays);

        var created = await db.Tickets.AsNoTracking()
            .Where(t => t.CreatedAt >= since)
            .Select(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        // Same definition as "resolved today": the day of the ticket's current ResolvedAt, which covers Resolved and
        // Closed and drops tickets that were reopened.
        var resolved = await db.Tickets.AsNoTracking()
            .Where(t => t.ResolvedAt >= since)
            .Select(t => t.ResolvedAt!.Value)
            .ToListAsync(cancellationToken);

        return Enumerable.Range(0, TrendDays)
            .Select(offset => since.AddDays(offset))
            .Select(day => new TrendPoint(
                DateOnly.FromDateTime(day),
                created.Count(at => at.Date == day),
                resolved.Count(at => at.Date == day)))
            .ToList();
    }

    private static IQueryable<Ticket> Filter(IQueryable<Ticket> tickets, TicketQuery query, DateTime now)
    {
        if (query.Status is { Count: > 0 } statuses)
        {
            tickets = tickets.Where(t => statuses.Contains(t.Status));
        }

        if (query.Priority is { Count: > 0 } priorities)
        {
            tickets = tickets.Where(t => priorities.Contains(t.Priority));
        }

        if (query.Category is { Count: > 0 } categories)
        {
            tickets = tickets.Where(t => categories.Contains(t.Category));
        }

        if (query.Assignee?.Trim() is { Length: > 0 } assignee)
        {
            tickets = string.Equals(assignee, TicketQuery.UnassignedFilter, StringComparison.OrdinalIgnoreCase)
                ? tickets.Where(t => t.Assignee == null)
                : tickets.Where(t => t.Assignee == assignee);
        }

        // The SLA filter runs in SQL, before paging, so totals and pages stay consistent.
        if (query.Sla is { Count: > 0 } slaStates)
        {
            tickets = tickets.Where(SlaPolicy.Matching(slaStates, now));
        }

        if (query.Attention == true)
        {
            tickets = tickets.Where(SlaPolicy.NeedsAttention(now));
        }

        if (query.CreatedFrom is { } createdFrom)
        {
            var start = StartOfDay(createdFrom);
            tickets = tickets.Where(t => t.CreatedAt >= start);
        }

        if (query.CreatedTo is { } createdTo)
        {
            var end = StartOfDay(createdTo.AddDays(1));
            tickets = tickets.Where(t => t.CreatedAt < end);
        }

        if (query.ResolvedFrom is { } resolvedFrom)
        {
            var start = StartOfDay(resolvedFrom);
            tickets = tickets.Where(t => t.ResolvedAt >= start);
        }

        if (query.ResolvedTo is { } resolvedTo)
        {
            var end = StartOfDay(resolvedTo.AddDays(1));
            tickets = tickets.Where(t => t.ResolvedAt < end);
        }

        if (query.Q?.Trim() is { Length: > 0 } text)
        {
            var pattern = $"%{EscapeLike(text)}%";
            tickets = tickets.Where(t =>
                EF.Functions.Like(t.Title, pattern, "\\")
                || EF.Functions.Like(t.Description, pattern, "\\")
                || EF.Functions.Like(t.CustomerName, pattern, "\\")
                || EF.Functions.Like(t.CustomerEmail, pattern, "\\"));
        }

        return tickets;
    }

    // Id is the final tie-breaker so pages stay stable when the sort column has duplicates. Within one priority the
    // nearest deadline comes first in either direction, which is the order the Needs attention view relies on.
    private static IOrderedQueryable<Ticket> Sort(IQueryable<Ticket> tickets, TicketSortField field, bool descending) =>
        field switch
        {
            TicketSortField.UpdatedAt => OrderBy(tickets, t => t.UpdatedAt, descending),
            TicketSortField.Priority => (descending ? tickets.OrderByDescending(t => t.Priority) : tickets.OrderBy(t => t.Priority))
                .ThenBy(t => t.DueAt)
                .ThenBy(t => t.Id),
            TicketSortField.Status => OrderBy(tickets, t => t.Status, descending),
            TicketSortField.DueAt => OrderBy(tickets, t => t.DueAt, descending),
            _ => OrderBy(tickets, t => t.CreatedAt, descending),
        };

    private static IOrderedQueryable<Ticket> OrderBy<TKey>(
        IQueryable<Ticket> tickets, Expression<Func<Ticket, TKey>> key, bool descending) =>
        descending
            ? tickets.OrderByDescending(key).ThenByDescending(t => t.Id)
            : tickets.OrderBy(key).ThenBy(t => t.Id);

    private static DateTime StartOfDay(DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    private static string EscapeLike(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
