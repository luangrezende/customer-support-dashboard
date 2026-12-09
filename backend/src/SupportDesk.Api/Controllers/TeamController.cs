using Microsoft.AspNetCore.Mvc;
using SupportDesk.Application.Team;

namespace SupportDesk.Api.Controllers;

[ApiController]
[Route("api/team")]
public sealed class TeamController(ITeamDirectory team) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public IActionResult List() => Ok(team.Members);
}
