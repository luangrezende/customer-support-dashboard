namespace SupportDesk.Api.Http;

internal static class SecurityHeaders
{
    // Set when the response starts, so error handling that resets the response cannot drop them.
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";

                return Task.CompletedTask;
            });

            return next(context);
        });
}
