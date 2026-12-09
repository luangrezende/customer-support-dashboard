using FluentValidation;
using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Comments;

// Comments are append-only history, so they never touch the ticket row: its version and updatedAt only move
// when the ticket's own fields change, and a comment cannot cause an edit conflict.
public sealed class CommentService(
    ITicketRepository repository,
    TimeProvider clock,
    IValidator<AddCommentRequest> validator) : ICommentService
{
    public async Task<Result<IReadOnlyList<CommentView>>> ListAsync(int ticketId, CancellationToken cancellationToken)
    {
        var comments = await repository.GetCommentsAsync(ticketId, cancellationToken);
        if (comments is null)
        {
            return Error.TicketNotFound(ticketId);
        }

        return comments.Select(comment => comment.ToView()).ToList();
    }

    public async Task<Result<CommentView>> AddAsync(
        int ticketId, AddCommentRequest request, string actor, CancellationToken cancellationToken)
    {
        if (await validator.ValidateAsync(request, cancellationToken) is { IsValid: false } invalid)
        {
            return invalid.ToError();
        }

        var ticket = await repository.FindAsync(ticketId, cancellationToken);
        if (ticket is null)
        {
            return Error.TicketNotFound(ticketId);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var comment = new Comment { Author = actor, Body = request.Body.Trim(), CreatedAt = now };
        ticket.Comments.Add(comment);
        ticket.Events.Add(new TicketEvent { Actor = actor, At = now, Kind = TicketEventKind.Commented });

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (RowMissingException)
        {
            return Error.TicketNotFound(ticketId);
        }

        return comment.ToView();
    }

    public async Task<Result> DeleteAsync(int ticketId, int commentId, string actor, CancellationToken cancellationToken)
    {
        var ticket = await repository.FindAsync(ticketId, cancellationToken);
        if (ticket is null)
        {
            return Error.TicketNotFound(ticketId);
        }

        var comment = await repository.FindCommentAsync(ticketId, commentId, cancellationToken);
        if (comment is null)
        {
            return Error.CommentNotFound(commentId);
        }

        repository.Remove(comment);
        ticket.Events.Add(new TicketEvent
        {
            Actor = actor,
            At = clock.GetUtcNow().UtcDateTime,
            Kind = TicketEventKind.DeletedComment,
        });

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (RowMissingException)
        {
            return Error.CommentNotFound(commentId);
        }

        return Result.Success;
    }
}
