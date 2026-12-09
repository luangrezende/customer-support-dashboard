using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SupportDesk.Infrastructure.Persistence.Seeding;

namespace SupportDesk.Infrastructure.Persistence;

// The sample data is built around the time it was seeded, so on a long-running public demo the SLA states drift
// until nearly everything is breached, and visitors' edits pile up. This puts a fresh copy back once the seed is old
// enough and nobody has changed anything for a while.
public sealed class DemoDataRefresher(
    SupportDeskDbContext db,
    TimeProvider clock,
    IOptions<DemoRefreshOptions> options,
    IOptions<SeedingOptions> seeding)
{
    public bool Enabled => seeding.Value.Enabled && options.Value.RefreshAfterHours > 0;

    public static bool IsDue(DemoRefreshOptions options, DateTime seededAt, DateTime lastActivityAt, DateTime now) =>
        options.RefreshAfterHours > 0
        && now - seededAt >= TimeSpan.FromHours(options.RefreshAfterHours)
        && now - lastActivityAt >= TimeSpan.FromMinutes(options.QuietMinutes);

    public async Task<bool> RefreshIfDueAsync(CancellationToken cancellationToken)
    {
        if (!Enabled)
        {
            return false;
        }

        var seed = await db.SeedMarkers.AsNoTracking()
            .SingleOrDefaultAsync(m => m.Name == SupportDeskSeeder.MarkerName, cancellationToken);
        if (seed is null)
        {
            return false;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (!IsDue(options.Value, seed.AppliedAt, await LastActivityAsync(cancellationToken), now))
        {
            return false;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Comments.ExecuteDeleteAsync(cancellationToken);
        await db.Events.ExecuteDeleteAsync(cancellationToken);
        await db.Tickets.ExecuteDeleteAsync(cancellationToken);
        await db.SeedMarkers.ExecuteDeleteAsync(cancellationToken);
        await ResetIdSequencesAsync(cancellationToken);
        await new SupportDeskSeeder(db, clock).SeedAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    // Ticket updates and comments are the only writes that leave a timestamp; a delete does not, which only means
    // the refresh may come a little sooner after one.
    private async Task<DateTime> LastActivityAsync(CancellationToken cancellationToken)
    {
        var lastUpdate = await db.Tickets.OrderByDescending(t => t.UpdatedAt).Select(t => t.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        var lastComment = await db.Comments.OrderByDescending(c => c.CreatedAt).Select(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return lastUpdate > lastComment ? lastUpdate : lastComment;
    }

    // Without this, tickets created after a refresh would continue from the highest id ever used instead of
    // following the sample set, as they do after the first seed.
    private async Task ResetIdSequencesAsync(CancellationToken cancellationToken)
    {
        var hasSequences = await db.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS \"Value\" FROM sqlite_master WHERE type = 'table' AND name = 'sqlite_sequence'")
            .SingleAsync(cancellationToken) > 0;
        if (hasSequences)
        {
            await db.Database.ExecuteSqlRawAsync("DELETE FROM sqlite_sequence", cancellationToken);
        }
    }
}
