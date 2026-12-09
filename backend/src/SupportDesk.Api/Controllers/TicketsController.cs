using Microsoft.AspNetCore.Mvc;
using SupportDesk.Api.Http;
using SupportDesk.Application.Tickets;
using SupportDesk.Application.Tickets.Dtos;

namespace SupportDesk.Api.Controllers;

[ApiController]
[Route("api/tickets")]
[ProducesErrorResponseType(typeof(ProblemDetails))]
public sealed class TicketsController(ITicketService tickets, ILogger<TicketsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<TicketPage>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] TicketQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await tickets.ListAsync(query, cancellationToken));

    [HttpGet("overview")]
    [ProducesResponseType<TicketOverview>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken) =>
        Ok(await tickets.GetOverviewAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<TicketDetail>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await tickets.GetAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType<TicketDetail>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [RequireActor]
    public async Task<IActionResult> Create(CreateTicketRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(
            await tickets.CreateAsync(request, Request.GetActor(), cancellationToken),
            ticket => CreatedAtAction(nameof(Get), new { id = ticket.Id }, ticket));

    [HttpPatch("{id:int}")]
    [ProducesResponseType<TicketDetail>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [RequireActor]
    public async Task<IActionResult> Update(int id, UpdateTicketRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await tickets.UpdateAsync(id, request, Request.GetActor(), cancellationToken));

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [RequireActor]
    public async Task<IActionResult> Delete(int id, [FromQuery] int? version, CancellationToken cancellationToken)
    {
        var result = await tickets.DeleteAsync(id, version, cancellationToken);
        if (result.IsSuccess && logger.IsEnabled(LogLevel.Information))
        {
            // The ticket's history goes with it, so the log is the only record of who removed it.
            logger.LogInformation("Ticket {TicketId} deleted by {Actor}", id, Request.GetActor());
        }

        return this.ToNoContent(result);
    }

    [HttpPost("bulk")]
    [ProducesResponseType<BulkUpdateResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [RequireActor]
    public async Task<IActionResult> BulkUpdate(BulkUpdateRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await tickets.BulkUpdateAsync(request, Request.GetActor(), cancellationToken));
}
