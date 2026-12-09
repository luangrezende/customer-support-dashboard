namespace SupportDesk.Application.Comments;

public sealed record CommentView(int Id, int TicketId, string Author, string Body, DateTime CreatedAt);
