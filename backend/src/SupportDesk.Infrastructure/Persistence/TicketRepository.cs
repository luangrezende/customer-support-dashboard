using System.Linq.Expressions;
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
    public async Task<TicketSearchResult> SearchAsync(TicketQuery query, DateTime now, CancellationToken cancellationToken)
    {
        var filtered = Filter(db.Tickets.AsNoTracking(), query, now);

        var total = await filtered.CountAsync(cancellationToken);
        var rows = await Sort(filtered, query.Sort, query.Dir == SortDirection.Desc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TicketListRow(t, t.Comments.Count))
            .ToListAsync(cancellationToken);

        return new TicketSearchResult(rows, total);
    }

    public async Task<TicketOverview> GetOverviewAsync(DateTime now, CancellationToken cancellationToken)
    {
        var todayStart = now.Date;
        var tickets = db.Tickets.AsNoTracking();
        var unresolved = tickets.Where(t => t.ResolvedAt == null);

        var open = await tickets.CountAsync(t => t.Status == TicketStatus.Open, cancellationToken);
        var inProgress = await tickets.CountAsync(t => t.Status == TicketStatus.InProgress, cancellationToken);
        var resolvedToday = await tickets.CountAsync(t => t.ResolvedAt >= todayStart, cancellationToken);
        var createdToday = await tickets.CountAsync(t => t.CreatedAt >= todayStart, cancellationToken);
        var unassigned = await unresolved.CountAsync(t => t.Assignee == null, cancellationToken);
        var atRisk = await unresolved.CountAsync(SlaPolicy.Matching([SlaState.AtRisk], now), cancellationToken);
        var breached = await unresolved.CountAsync(SlaPolicy.Matching([SlaState.Breached], now), cancellationToken);

        var byPriority = await unresolved
            .GroupBy(t => t.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Priority, g => g.Count, cancellationToken);

        return new TicketOverview(
            open,
            inProgress,
            resolvedToday,
            createdToday,
            unassigned,
            atRisk,
            breached,
            new PriorityCounts(
                byPriority.GetValueOrDefault(TicketPriority.Low),
                byPriority.GetValueOrDefault(TicketPriority.Medium),
                byPriority.GetValueOrDefault(TicketPriority.High)));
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
            throw new ConcurrencyConflictException(exception);
        }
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

        if (query.Sla is { Count: > 0 } slaStates)
        {
            tickets = tickets.Where(SlaPolicy.Matching(slaStates, now));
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

    // Id is the final tie-breaker so pages stay stable when the sort column has duplicates.
    private static IOrderedQueryable<Ticket> Sort(IQueryable<Ticket> tickets, TicketSortField field, bool descending) =>
        field switch
        {
            TicketSortField.UpdatedAt => OrderBy(tickets, t => t.UpdatedAt, descending),
            TicketSortField.Priority => OrderBy(tickets, t => t.Priority, descending),
            TicketSortField.Status => OrderBy(tickets, t => t.Status, descending),
            TicketSortField.DueAt => OrderBy(tickets, t => t.DueAt, descending),
            _ => OrderBy(tickets, t => t.CreatedAt, descending),
        };

    private static IOrderedQueryable<Ticket> OrderBy<TKey>(
        IQueryable<Ticket> tickets, Expression<Func<Ticket, TKey>> key, bool descending) =>
        descending
            ? tickets.OrderByDescending(key).ThenByDescending(t => t.Id)
            : tickets.OrderBy(key).ThenBy(t => t.Id);

    private static string EscapeLike(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
