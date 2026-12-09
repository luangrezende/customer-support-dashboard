using Microsoft.AspNetCore.Diagnostics;
using SupportDesk.Application.Common;

namespace SupportDesk.Api.Http;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        Error error;
        if (exception is ConcurrencyConflictException conflict)
        {
            error = new Error(ErrorCodes.TicketVersionConflict, conflict.Message);
        }
        else
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            error = new Error(ErrorCodes.InternalError, "An unexpected error occurred.");
        }

        var problem = ApiProblems.Create(httpContext, error);
        httpContext.Response.StatusCode = problem.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, ApiProblems.ContentType, cancellationToken);

        return true;
    }
}
