namespace SupportDesk.Domain.Entities;

public sealed class Comment
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public required string Author { get; set; }

    public required string Body { get; set; }

    public DateTime CreatedAt { get; set; }
}
