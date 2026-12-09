using SupportDesk.Domain.Entities;

namespace SupportDesk.Application.Comments;

internal static class CommentMapper
{
    public static CommentView ToView(this Comment comment) =>
        new(comment.Id, comment.TicketId, comment.Author, comment.Body, comment.CreatedAt);
}
