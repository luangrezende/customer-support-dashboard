using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using SupportDesk.Application.Comments;
using SupportDesk.Application.Common;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Persistence;

namespace SupportDesk.Tests.Application;

// Two contexts share one SQLite connection; a competing write lands between the service's reads and its save.
public sealed class CommentRaceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly BeforeSaveInterceptor _interceptor = new();
    private readonly SupportDeskDbContext _db;
    private readonly SupportDeskDbContext _rival;
    private readonly CommentService _comments;
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));

    public CommentRaceTests()
    {
        _connection.Open();
        _db = new SupportDeskDbContext(
            new DbContextOptionsBuilder<SupportDeskDbContext>().UseSqlite(_connection).AddInterceptors(_interceptor).Options);
        _db.Database.EnsureCreated();
        _rival = new SupportDeskDbContext(new DbContextOptionsBuilder<SupportDeskDbContext>().UseSqlite(_connection).Options);
        _comments = new CommentService(new TicketRepository(_db), _clock, new AddCommentRequestValidator());
    }

    public void Dispose()
    {
        _db.Dispose();
        _rival.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Deleting_a_comment_that_another_request_just_deleted_is_not_found()
    {
        var ticketId = await SeedTicketAsync();
        var comment = (await _comments.AddAsync(ticketId, new("Looking into it"), "Tester", CancellationToken.None)).Value;
        _db.ChangeTracker.Clear();
        _interceptor.Before = () => _rival.Comments.ExecuteDeleteAsync();

        var result = await _comments.DeleteAsync(ticketId, comment.Id, "Tester", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.CommentNotFound, result.Error.Code);
    }

    [Fact]
    public async Task Adding_a_comment_to_a_ticket_deleted_in_the_meantime_is_not_found()
    {
        var ticketId = await SeedTicketAsync();
        _db.ChangeTracker.Clear();
        _interceptor.Before = () => _rival.Tickets.ExecuteDeleteAsync();

        var result = await _comments.AddAsync(ticketId, new("Looking into it"), "Tester", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.TicketNotFound, result.Error.Code);
    }

    private async Task<int> SeedTicketAsync()
    {
        var ticket = Ticket.Create("Cannot export report", "The export spins forever.", TicketPriority.Medium, _clock.GetUtcNow().UtcDateTime);
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        return ticket.Id;
    }

    private sealed class BeforeSaveInterceptor : SaveChangesInterceptor
    {
        public Func<Task>? Before { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Before is { } action)
            {
                Before = null;
                await action();
            }

            return result;
        }
    }
}
