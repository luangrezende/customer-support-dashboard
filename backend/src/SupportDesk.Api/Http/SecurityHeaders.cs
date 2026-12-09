using Microsoft.Net.Http.Headers;

namespace SupportDesk.Api.Http;

internal static class SecurityHeaders
{
    // The built UI loads only its own fingerprinted scripts, styles and fonts, with no inline code, so everything
    // can be limited to the same origin. Development is left out because the API docs page loads from a CDN.
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; " +
        "connect-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

    private const string PermissionsPolicy = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";

    // Set when the response starts, so error handling that resets the response cannot drop them.
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, bool isDevelopment) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Permissions-Policy"] = PermissionsPolicy;
                if (!isDevelopment)
                {
                    headers.ContentSecurityPolicy = ContentSecurityPolicy;
                }

                // API responses carry customer data and change on every write; no browser or proxy should keep them.
                if (context.Request.Path.StartsWithSegments("/api") && !headers.ContainsKey(HeaderNames.CacheControl))
                {
                    headers.CacheControl = "no-store";
                }

                return Task.CompletedTask;
            });

            return next(context);
        });
}
