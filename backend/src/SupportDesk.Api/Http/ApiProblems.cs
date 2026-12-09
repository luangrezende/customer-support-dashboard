using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using SupportDesk.Application.Common;

namespace SupportDesk.Api.Http;

// The only place where an application Error becomes an HTTP problem response.
internal static class ApiProblems
{
    public const string ContentType = "application/problem+json";

    public static ProblemDetails Create(HttpContext httpContext, Error error)
    {
        var status = StatusFor(error.Code);
        var problem = new ProblemDetails
        {
            Status = status,
            Title = ReasonPhrases.GetReasonPhrase(status),
            Detail = error.Message,
            Instance = httpContext.Request.Path,
        };

        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = TraceId(httpContext);
        foreach (var (key, value) in error.Extensions ?? new Dictionary<string, object>())
        {
            problem.Extensions[key] = value;
        }

        if (error.Details is not null)
        {
            problem.Extensions["errors"] = error.Details;
        }

        return problem;
    }

    public static ObjectResult ToResult(HttpContext httpContext, Error error)
    {
        var problem = Create(httpContext, error);

        return new ObjectResult(problem) { StatusCode = problem.Status, ContentTypes = { ContentType } };
    }

    // Same source as the framework's own problem responses, so every error can be matched to its trace.
    public static string TraceId(HttpContext httpContext) => Activity.Current?.Id ?? httpContext.TraceIdentifier;

    // Problems written by the pipeline itself (unknown route, wrong method, body too large) get a code as well,
    // so clients can always switch on `code`.
    public static void Complete(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Instance ??= context.HttpContext.Request.Path;
        problem.Extensions["traceId"] = TraceId(context.HttpContext);
        problem.Extensions.TryAdd("code", CodeFor(problem.Status));
    }

    private static string CodeFor(int? status) => status switch
    {
        StatusCodes.Status400BadRequest => ErrorCodes.ValidationFailed,
        StatusCodes.Status404NotFound => ErrorCodes.NotFound,
        StatusCodes.Status405MethodNotAllowed => ErrorCodes.MethodNotAllowed,
        StatusCodes.Status413PayloadTooLarge => ErrorCodes.PayloadTooLarge,
        StatusCodes.Status415UnsupportedMediaType => ErrorCodes.UnsupportedMediaType,
        StatusCodes.Status429TooManyRequests => ErrorCodes.RateLimited,
        >= StatusCodes.Status500InternalServerError => ErrorCodes.InternalError,
        _ => $"HTTP_{status}",
    };

    private static int StatusFor(string code) => code switch
    {
        ErrorCodes.ValidationFailed or ErrorCodes.UnknownActor => StatusCodes.Status400BadRequest,
        ErrorCodes.TicketNotFound or ErrorCodes.CommentNotFound => StatusCodes.Status404NotFound,
        ErrorCodes.TicketVersionConflict => StatusCodes.Status409Conflict,
        ErrorCodes.RateLimited => StatusCodes.Status429TooManyRequests,
        _ => StatusCodes.Status500InternalServerError,
    };
}
