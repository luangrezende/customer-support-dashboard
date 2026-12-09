using Microsoft.Net.Http.Headers;

namespace SupportDesk.Api.Http;

internal static class SpaHosting
{
    public static void UseSpaHosting(this WebApplication app)
    {
        var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");

        app.UseStaticFiles(new StaticFileOptions
        {
            // Vite fingerprints everything under /assets, so those files never change at the same URL.
            OnPrepareResponse = context =>
            {
                if (context.Context.Request.Path.StartsWithSegments("/assets"))
                {
                    context.Context.Response.Headers[HeaderNames.CacheControl] = "public, max-age=31536000, immutable";
                }
            },
        });

        // A page load of a client-side route such as /tickets/42 gets the app. Only requests no endpoint matched
        // reach this point, so API routes keep their 404 and 405 problem responses.
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            if (context.GetEndpoint() is not null
                || !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
                || request.Path.StartsWithSegments("/api")
                || Path.HasExtension(request.Path.Value))
            {
                await next(context);
                return;
            }

            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers[HeaderNames.CacheControl] = "no-cache";
            await context.Response.SendFileAsync(index, context.RequestAborted);
        });
    }
}
