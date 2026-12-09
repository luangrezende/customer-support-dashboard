using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Common;
using SupportDesk.Infrastructure.Assist;

namespace SupportDesk.Api.Http;

// Assist endpoints call a paid model, so each client address gets a fixed number of calls per window.
internal static class AssistRateLimiting
{
    public const string PolicyName = "assist";

    public static IServiceCollection AddAssistRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = RejectAsync;
            options.AddPolicy(PolicyName, context =>
            {
                // Read per request so the limits follow the validated options of the running host.
                var limits = context.RequestServices.GetRequiredService<IOptions<AssistOptions>>().Value.RateLimit;

                return RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limits.PermitLimit,
                        Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                        QueueLimit = limits.QueueLimit,
                        AutoReplenishment = true,
                    });
            });
        });

    private static async ValueTask RejectAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var delay)
            ? (int)Math.Ceiling(delay.TotalSeconds)
            : http.RequestServices.GetRequiredService<IOptions<AssistOptions>>().Value.RateLimit.WindowSeconds;

        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        http.Response.Headers.RetryAfter = retryAfter.ToString(CultureInfo.InvariantCulture);

        var problem = ApiProblems.Create(
            http,
            new Error(
                ErrorCodes.RateLimited,
                "Too many assist requests. Try again later.",
                Extensions: new Dictionary<string, object> { ["retryAfterSeconds"] = retryAfter }));
        await http.Response.WriteAsJsonAsync(problem, options: null, ApiProblems.ContentType, cancellationToken);
    }
}
