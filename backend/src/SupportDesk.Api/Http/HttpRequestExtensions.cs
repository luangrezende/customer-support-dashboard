using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SupportDesk.Application.Common;
using SupportDesk.Application.Team;

namespace SupportDesk.Api.Http;

internal static class HttpRequestExtensions
{
    public const string ActorHeader = "X-Actor";

    private const string ActorItem = "SupportDesk.Actor";

    // Only valid on actions marked with [RequireActor], which validate the header and store the canonical name.
    public static string GetActor(this HttpRequest request) =>
        request.HttpContext.Items[ActorItem] as string
            ?? throw new InvalidOperationException("The action must be marked with [RequireActor] to read the actor.");

    internal static void SetActor(HttpContext context, string actor) => context.Items[ActorItem] = actor;
}

// Rejects a request whose X-Actor header does not name the Support Manager or a team member.
[AttributeUsage(AttributeTargets.Method)]
internal sealed class RequireActorAttribute() : ServiceFilterAttribute(typeof(ActorFilter));

internal sealed class ActorFilter(ITeamDirectory team) : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var header = context.HttpContext.Request.Headers[HttpRequestExtensions.ActorHeader].ToString();
        var actor = ActorName.Resolve(header, team.Members);
        if (actor.IsSuccess)
        {
            HttpRequestExtensions.SetActor(context.HttpContext, actor.Value);
        }
        else
        {
            context.Result = ApiProblems.ToResult(context.HttpContext, actor.Error);
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
