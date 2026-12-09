using FluentValidation;
using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets.Dtos;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Tickets;

public sealed class TicketService(
    ITicketRepository repository,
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
        var items = found.Rows.Select(row => row.Ticket.ToSummary(row.CommentCount, now)).ToList();

        return new TicketPage(items, found.Total, query.Page, query.PageSize);
    }

    public Task<TicketOverview> GetOverviewAsync(CancellationToken cancellationToken) =>
        repository.GetOverviewAsync(Now(), cancellationToken);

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
        ticket.Assignee = request.Assignee.TrimToNull();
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
            return Error.VersionConflict(id);
        }

        if (TicketPatcher.RemovesAllContactDetails(ticket, request))
        {
            return Error.Validation(new Dictionary<string, string[]>
            {
                ["customerName"] = ["Provide a customer name or a customer email."],
            });
        }

        var now = Now();
        if (Record(ticket, TicketPatcher.Apply(ticket, request, now), actor, now))
        {
            await repository.SaveChangesAsync(cancellationToken);
        }

        return ticket.ToDetail(now);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var ticket = await repository.FindAsync(id, cancellationToken);
        if (ticket is null)
        {
            return Error.TicketNotFound(id);
        }

        repository.Remove(ticket);
        await repository.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    public async Task<Result<BulkUpdateResult>> BulkUpdateAsync(
        BulkUpdateRequest request, string actor, CancellationToken cancellationToken)
    {
        if (await bulkValidator.ValidateAsync(request, cancellationToken) is { IsValid: false } invalid)
        {
            return invalid.ToError();
        }

        var patch = new UpdateTicketRequest(null, null, null, null, null, request.Status, request.Priority, null, request.Assignee);
        var tickets = await repository.FindManyAsync(request.Ids.Distinct().ToList(), cancellationToken);

        var now = Now();
        var updated = tickets.Count(ticket => Record(ticket, TicketPatcher.Apply(ticket, patch, now), actor, now));
        if (updated > 0)
        {
            await repository.SaveChangesAsync(cancellationToken);
        }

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
