using Microsoft.AspNetCore.Mvc;
using SupportDesk.Api.Http;
using SupportDesk.Application.Comments;

namespace SupportDesk.Api.Controllers;

[ApiController]
[Route("api/tickets/{ticketId:int}/comments")]
[ProducesErrorResponseType(typeof(ProblemDetails))]
public sealed class CommentsController(ICommentService comments) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CommentView>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(int ticketId, CancellationToken cancellationToken) =>
        this.ToActionResult(await comments.ListAsync(ticketId, cancellationToken));

    [HttpPost]
    [ProducesResponseType<CommentView>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [RequireActor]
    public async Task<IActionResult> Add(int ticketId, AddCommentRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(
            await comments.AddAsync(ticketId, request, Request.GetActor(), cancellationToken),
            comment => CreatedAtAction(nameof(List), new { ticketId }, comment));

    [HttpDelete("{commentId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [RequireActor]
    public async Task<IActionResult> Delete(int ticketId, int commentId, CancellationToken cancellationToken) =>
        this.ToNoContent(await comments.DeleteAsync(ticketId, commentId, Request.GetActor(), cancellationToken));
}
