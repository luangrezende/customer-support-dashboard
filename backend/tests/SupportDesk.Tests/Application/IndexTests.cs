using Microsoft.EntityFrameworkCore;
using SupportDesk.Domain.Entities;
using SupportDesk.Tests.Support;

namespace SupportDesk.Tests.Application;

public sealed class IndexTests : IDisposable
{
    private readonly TestEnvironment _env = new();

    public void Dispose() => _env.Dispose();

    [Theory]
    [InlineData(nameof(Ticket.ResolvedAt))]
    [InlineData(nameof(Ticket.AtRiskFrom))]
    [InlineData(nameof(Ticket.UpdatedAt))]
    [InlineData(nameof(Ticket.DueAt))]
    [InlineData(nameof(Ticket.CreatedAt))]
    public void The_columns_behind_sorting_and_the_sla_queries_are_indexed(string property)
    {
        var tickets = _env.Db.Model.FindEntityType(typeof(Ticket))!;

        Assert.Contains(tickets.GetIndexes(), index => index.Properties is [var only] && only.Name == property);
    }
}
