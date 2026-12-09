using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Application.Tickets;

public interface ITicketRepository
{
    Task<TicketSearchResult> SearchAsync(TicketQuery query, DateTime now, CancellationToken cancellationToken);

    Task<TicketOverview> GetOverviewAsync(DateTime now, IReadOnlyList<string> team, CancellationToken cancellationToken);

    Task<Ticket?> FindAsync(int id, CancellationToken cancellationToken);

    Task<Ticket?> FindWithDetailsAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Ticket>> FindManyAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, int>> CountCommentsAsync(IReadOnlyCollection<int> ticketIds, CancellationToken cancellationToken);

    // Null when the ticket does not exist, so callers can tell that apart from a ticket without comments.
    Task<IReadOnlyList<Comment>?> GetCommentsAsync(int ticketId, CancellationToken cancellationToken);

    Task<Comment?> FindCommentAsync(int ticketId, int commentId, CancellationToken cancellationToken);

    void Add(Ticket ticket);

    void Remove(Ticket ticket);

    void Remove(Comment comment);

    // Saves everything staged, atomically. Throws ConcurrencyConflictException when a ticket's version moved and
    // RowMissingException when a comment, or the ticket it belongs to, was removed concurrently.
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
