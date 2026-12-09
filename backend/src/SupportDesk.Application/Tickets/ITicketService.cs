using SupportDesk.Application.Common;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Application.Tickets;

public interface ITicketService
{
    Task<Result<TicketPage>> ListAsync(TicketQuery query, CancellationToken cancellationToken);

    Task<TicketOverview> GetOverviewAsync(CancellationToken cancellationToken);

    Task<Result<TicketDetail>> GetAsync(int id, CancellationToken cancellationToken);

    Task<Result<TicketDetail>> CreateAsync(CreateTicketRequest request, string actor, CancellationToken cancellationToken);

    Task<Result<TicketDetail>> UpdateAsync(int id, UpdateTicketRequest request, string actor, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(int id, int? version, CancellationToken cancellationToken);

    Task<Result<BulkUpdateResult>> BulkUpdateAsync(BulkUpdateRequest request, string actor, CancellationToken cancellationToken);
}
