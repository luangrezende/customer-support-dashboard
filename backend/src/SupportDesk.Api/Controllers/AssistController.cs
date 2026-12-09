using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SupportDesk.Api.Http;
using SupportDesk.Application.Assist;

namespace SupportDesk.Api.Controllers;

[ApiController]
[Route("api")]
[ProducesErrorResponseType(typeof(ProblemDetails))]
[EnableRateLimiting(AssistRateLimiting.PolicyName)]
[ProducesResponseType(StatusCodes.Status429TooManyRequests)]
public sealed class AssistController(IAssistService assist) : ControllerBase
{
    [HttpPost("assist/triage")]
    [ProducesResponseType<TriageSuggestion>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Triage(TriageRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await assist.TriageAsync(request, cancellationToken));

    [HttpPost("tickets/{id:int}/assist/summary")]
    [ProducesResponseType<AssistSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Summary(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await assist.SummarizeAsync(id, cancellationToken));

    [HttpPost("tickets/{id:int}/assist/reply")]
    [ProducesResponseType<AssistReplyDraft>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reply(int id, CancellationToken cancellationToken) =>
        this.ToActionResult(await assist.DraftReplyAsync(id, cancellationToken));
}
