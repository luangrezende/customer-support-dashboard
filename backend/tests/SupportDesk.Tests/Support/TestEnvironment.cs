using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SupportDesk.Application.Comments;
using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Application.Tickets.Validators;
using SupportDesk.Domain.Enums;
using SupportDesk.Infrastructure.Persistence;
using SupportDesk.Infrastructure.Team;

namespace SupportDesk.Tests.Support;

// Real services and repository over an in-memory SQLite database, with a controllable clock.
internal sealed class TestEnvironment : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestEnvironment()
    {
        _connection.Open();
        Db = new SupportDeskDbContext(new DbContextOptionsBuilder<SupportDeskDbContext>().UseSqlite(_connection).Options);
        Db.Database.EnsureCreated();

        var repository = new TicketRepository(Db);
        var team = new MockTeamDirectory();
        Tickets = new TicketService(
            repository,
            team,
            Clock,
            new TicketQueryValidator(),
            new CreateTicketRequestValidator(team),
            new UpdateTicketRequestValidator(team),
            new BulkUpdateRequestValidator(team));
        Comments = new CommentService(repository, Clock, new AddCommentRequestValidator());
    }

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));

    public SupportDeskDbContext Db { get; }

    public TicketService Tickets { get; }

    public CommentService Comments { get; }

    public DateTime Now => Clock.GetUtcNow().UtcDateTime;

    public async Task<TicketDetail> CreateAsync(
        string title = "Cannot export report",
        TicketPriority priority = TicketPriority.Medium,
        string? assignee = null,
        string? customerName = "Priya Nair",
        string? customerEmail = null)
    {
        var result = await Tickets.CreateAsync(
            new CreateTicketRequest(title, "The export spins forever.", customerName, customerEmail, priority, null, assignee),
            "Tester",
            CancellationToken.None);

        return result.Value;
    }

    public static UpdateTicketRequest Patch(
        int version,
        Optional<TicketStatus?> status = default,
        Optional<TicketPriority?> priority = default,
        Optional<string?> assignee = default,
        Optional<string?> title = default,
        Optional<string?> customerName = default,
        Optional<string?> customerEmail = default) =>
        new(version, title, default, customerName, customerEmail, status, priority, default, assignee);

    public static Optional<T> Set<T>(T? value) => new(true, value);

    public static Optional<string?> Text(string? value) => new(true, value);

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
