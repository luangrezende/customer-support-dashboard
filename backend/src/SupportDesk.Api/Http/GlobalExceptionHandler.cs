using Microsoft.AspNetCore.Diagnostics;
using SupportDesk.Application.Common;

namespace SupportDesk.Api.Http;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            // The client went away; there is nobody to answer and nothing to fix. 499 keeps it out of the 5xx counts.
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Request {Method} {Path} was cancelled by the client", httpContext.Request.Method, httpContext.Request.Path);
            }

            httpContext.Response.StatusCode = 499;

            return true;
        }

        logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        var problem = ApiProblems.Create(
            httpContext, new Error(ErrorCodes.InternalError, "An unexpected error occurred."));
        httpContext.Response.StatusCode = problem.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, ApiProblems.ContentType, cancellationToken);

        return true;
    }
}
