using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Common;

namespace SupportDesk.Api.Http;

// Abuse protection for the whole API. The client address is HttpContext.Connection.RemoteIpAddress, which
// UseForwardedHeaders has already replaced with the address the edge proxy reported. ForwardLimit stays at its
// default of 1, so only the rightmost entry of the client address header counts; where the edge does not append
// to X-Forwarded-For, ForwardedHeaders:ForwardedForHeaderName points at the header it overwrites instead, so a
// client cannot pick its own partition.
internal static class ApiRateLimiting
{
    private const string ApiPrefix = "/api";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<ApiRateLimitOptions>()
            .Bind(configuration.GetSection(ApiRateLimitOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ApiRateLimitOptions>, ApiRateLimitOptionsValidator>();

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = RejectAsync;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(Partition);
            options.AddAssistPolicy();
        });
    }

    public static string ClientKey(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static RateLimitPartition<string> Partition(HttpContext context)
    {
        // The health check and the UI (index.html, assets, app routes) are not part of the API surface.
        if (!context.Request.Path.StartsWithSegments(ApiPrefix))
        {
            return RateLimitPartition.GetNoLimiter("static");
        }

        // Read per request so the limits follow the validated options of the running host.
        var limits = context.RequestServices.GetRequiredService<IOptions<ApiRateLimitOptions>>().Value;
        var method = context.Request.Method;
        var isRead = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
        var budget = isRead ? limits.Reads : limits.Writes;

        return RateLimitPartition.GetFixedWindowLimiter(
            $"{(isRead ? "read" : "write")}:{ClientKey(context)}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = budget.PermitLimit,
                Window = TimeSpan.FromSeconds(budget.WindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true,
            });
    }

    private static async ValueTask RejectAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var delay)
            ? Math.Max(1, (int)Math.Ceiling(delay.TotalSeconds))
            : http.RequestServices.GetRequiredService<IOptions<ApiRateLimitOptions>>().Value.Reads.WindowSeconds;

        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        http.Response.Headers.RetryAfter = retryAfter.ToString(CultureInfo.InvariantCulture);

        var problem = ApiProblems.Create(
            http,
            new Error(
                ErrorCodes.RateLimited,
                $"Too many requests. Try again in {retryAfter} seconds.",
                Extensions: new Dictionary<string, object> { ["retryAfterSeconds"] = retryAfter }));
        await http.Response.WriteAsJsonAsync(problem, options: null, ApiProblems.ContentType, cancellationToken);
    }
}
