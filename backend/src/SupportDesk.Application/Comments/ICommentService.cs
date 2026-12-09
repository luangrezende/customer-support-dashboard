using SupportDesk.Application.Common;

namespace SupportDesk.Application.Comments;

public interface ICommentService
{
    Task<Result<IReadOnlyList<CommentView>>> ListAsync(int ticketId, CancellationToken cancellationToken);

    Task<Result<CommentView>> AddAsync(int ticketId, AddCommentRequest request, string actor, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(int ticketId, int commentId, string actor, CancellationToken cancellationToken);
}
