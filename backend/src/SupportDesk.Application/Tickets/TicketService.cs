using FluentValidation;
using SupportDesk.Application.Common;
using SupportDesk.Application.Team;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets;

public sealed class TicketService(
    ITicketRepository repository,
    ITeamDirectory team,
    TimeProvider clock,
    IValidator<TicketQuery> queryValidator,
    IValidator<CreateTicketRequest> createValidator,
    IValidator<UpdateTicketRequest> updateValidator,
    IValidator<BulkUpdateRequest> bulkValidator) : ITicketService
{
    public async Task<Result<TicketPage>> ListAsync(TicketQuery query, CancellationToken cancellationToken)
    {
        if (await queryValidator.ValidateAsync(query, cancellationToken) is { IsValid: false } invalid)
        {
            return invalid.ToError();
        }

        var now = Now();
        var found = await repository.SearchAsync(query, now, cancellationToken);
        var items = found.Rows.Select(row => row.ToSummary(now)).ToList();

        return new TicketPage(items, found.Total, query.Page, query.PageSize);
    }

    public Task<TicketOverview> GetOverviewAsync(CancellationToken cancellationToken) =>
        repository.GetOverviewAsync(Now(), team.Members, cancellationToken);

    public async Task<Result<TicketDetail>> GetAsync(int id, CancellationToken cancellationToken)
    {
        var ticket = await repository.FindWithDetailsAsync(id, cancellationToken);

        return ticket is null ? Error.TicketNotFound(id) : ticket.ToDetail(Now());
    }

    public async Task<Result<TicketDetail>> CreateAsync(
        CreateTicketRequest request, string actor, CancellationToken cancellationToken)
    {
        if (await createValidator.ValidateAsync(request, cancellationToken) is { IsValid: false } invalid)
        {
            return invalid.ToError();
        }

        var now = Now();
        var ticket = Ticket.Create(request.Title.Trim(), request.Description.Trim(), request.Priority!.Value, now);
        ticket.CustomerName = request.CustomerName.TrimToNull();
        ticket.CustomerEmail = request.CustomerEmail.TrimToNull();
        ticket.Category = request.Category ?? TicketCategory.General;
        ticket.Assignee = request.Assignee;
        ticket.Events.Add(NewEvent(actor, now, TicketEventKind.Created));

        repository.Add(ticket);
        await repository.SaveChangesAsync(cancellationToken);

        return ticket.ToDetail(now);
    }

    public async Task<Result<TicketDetail>> UpdateAsync(
        int id, UpdateTicketRequest request, string actor, CancellationToken cancellationToken)
    {
        if (await updateValidator.ValidateAsync(request, cancellationToken) is { IsValid: false } invalid)
        {
            return invalid.ToError();
        }

        var ticket = await repository.FindWithDetailsAsync(id, cancellationToken);
        if (ticket is null)
        {
            return Error.TicketNotFound(id);
        }

        if (ticket.Version != request.Version)
        {
            return Error.VersionConflict(id, ticket.Version);
        }

        if (TicketPatcher.CheckCustomerContact(ticket, request) is { } missingContact)
        {
            return missingContact;
        }

        var now = Now();
        if (Record(ticket, TicketPatcher.Apply(ticket, request, now), actor, now))
        {
            try
            {
                await repository.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyConflictException conflict)
            {
                return conflict.CurrentVersion is { } current ? Error.VersionConflict(id, current) : Error.TicketNotFound(id);
            }
        }

        return ticket.ToDetail(now);
    }

    public async Task<Result> DeleteAsync(int id, int? version, CancellationToken cancellationToken)
    {
        if (version is null)
        {
            return Error.Validation(new Dictionary<string, string[]>
            {
                ["version"] = ["The 'version' query parameter is required."],
            });
        }

        var ticket = await repository.FindAsync(id, cancellationToken);
        if (ticket is null)
        {
            return Error.TicketNotFound(id);
        }

        if (ticket.Version != version)
        {
            return Error.VersionConflict(id, ticket.Version);
        }

        repository.Remove(ticket);
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException conflict)
        {
            return conflict.CurrentVersion is { } current ? Error.VersionConflict(id, current) : Error.TicketNotFound(id);
        }

        return Result.Success;
    }

    // All-or-nothing: unknown tickets and stale versions are reported before anything is staged, and the
    // changes are saved in a single transaction.
    public async Task<Result<BulkUpdateResult>> BulkUpdateAsync(
        BulkUpdateRequest request, string actor, CancellationToken cancellationToken)
    {
        if (await bulkValidator.ValidateAsync(request, cancellationToken) is { IsValid: false } invalid)
        {
            return invalid.ToError();
        }

        var ids = request.Items.Select(item => item.Id).ToList();
        var tickets = (await repository.FindManyAsync(ids, cancellationToken)).ToDictionary(ticket => ticket.Id);

        var missing = ids.Where(id => !tickets.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            return Error.BulkMissing(missing);
        }

        var stale = request.Items.Where(item => tickets[item.Id].Version != item.Version).Select(item => item.Id).ToList();
        if (stale.Count > 0)
        {
            return Error.BulkConflict(stale);
        }

        var patch = new UpdateTicketRequest(
            null, default, default, default, default, request.Status, request.Priority, default, request.Assignee);
        var now = Now();
        foreach (var ticket in tickets.Values)
        {
            Record(ticket, TicketPatcher.Apply(ticket, patch, now), actor, now);
        }

        // Read before saving: once the changes are committed nothing may fail while the response is built.
        var commentCounts = await repository.CountCommentsAsync(ids, cancellationToken);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException conflict)
        {
            return Error.BulkConflict(conflict.TicketIds);
        }

        var updated = ids.Select(id => tickets[id].ToSummary(commentCounts.GetValueOrDefault(id), now)).ToList();

        return new BulkUpdateResult(updated);
    }

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;

    // Skips the version bump when nothing changed, so repeating a request is harmless.
    private static bool Record(Ticket ticket, List<FieldChange> changes, string actor, DateTime now)
    {
        if (changes.Count == 0)
        {
            return false;
        }

        foreach (var change in changes)
        {
            ticket.Events.Add(NewEvent(actor, now, TicketEventKind.Updated, change));
        }

        ticket.MarkChanged(now);
        return true;
    }

    private static TicketEvent NewEvent(string actor, DateTime at, TicketEventKind kind, FieldChange? change = null) =>
        new() { Actor = actor, At = at, Kind = kind, Field = change?.Field, From = change?.From, To = change?.To };
}
