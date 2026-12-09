using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SupportDesk.Infrastructure.Assist;

namespace SupportDesk.Api.Http;

// Assist endpoints call a paid model, so each client address gets a fixed number of calls per window.
// The policy applies on top of the global API limiter.
internal static class AssistRateLimiting
{
    public const string PolicyName = "assist";

    public static void AddAssistPolicy(this RateLimiterOptions options) =>
        options.AddPolicy(PolicyName, context =>
        {
            // Read per request so the limits follow the validated options of the running host.
            var limits = context.RequestServices.GetRequiredService<IOptions<AssistOptions>>().Value.RateLimit;

            return RateLimitPartition.GetFixedWindowLimiter(
                ApiRateLimiting.ClientKey(context),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limits.PermitLimit,
                    Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                    QueueLimit = limits.QueueLimit,
                    AutoReplenishment = true,
                });
        });
}
