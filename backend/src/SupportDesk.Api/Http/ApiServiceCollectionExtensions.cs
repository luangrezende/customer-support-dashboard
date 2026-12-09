using System.Net;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.HttpOverrides;
using SupportDesk.Api.Http;

namespace SupportDesk.Api;

internal static class ApiServiceCollectionExtensions
{
    public const string CorsPolicy = "Frontend";
    public const long MaxRequestBodyBytes = 256 * 1024;

    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddControllers(options =>
            {
                // Request bodies are validated by the FluentValidation validators, which report every problem
                // in one response; the implicit [Required] on non-nullable properties would pre-empt them.
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            })
            .AddJsonOptions(options => ApiJson.Configure(options.JsonSerializerOptions))
            .ConfigureApiBehaviorOptions(options =>
                options.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);

        services.Configure<JsonOptions>(options => ApiJson.Configure(options.SerializerOptions));
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddOpenApi();

        // Behind a reverse proxy the client address and scheme come from X-Forwarded-*; only the proxies listed
        // under ForwardedHeaders:KnownProxies (plus loopback) are trusted, so a client cannot spoof its address.
        // Platforms whose edge proxy has no fixed address (and is the only way in) set TrustAllProxies instead.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            if (configuration.GetValue<bool>("ForwardedHeaders:TrustAllProxies"))
            {
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
                return;
            }

            foreach (var proxy in configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }
        });
        services.AddScoped<ActorFilter>();
        services.AddAssistRateLimiting();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Location")));

        return services;
    }
}
