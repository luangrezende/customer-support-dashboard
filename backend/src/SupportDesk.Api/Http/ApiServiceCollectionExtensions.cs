using System.IO.Compression;
using System.Net;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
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
        services.AddProblemDetails(options => options.CustomizeProblemDetails = ApiProblems.Complete);
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddOpenApi();

        // Behind a reverse proxy the client address and scheme come from X-Forwarded-*; only the proxies listed
        // under ForwardedHeaders:KnownProxies (plus loopback) are trusted, so a client cannot spoof its address.
        // Platforms whose edge proxy has no fixed address (and is the only way in) set TrustAllProxies instead.
        // An edge that passes the client's own X-Forwarded-For through untouched names the header it does
        // overwrite (Railway: X-Real-IP) in ForwardedHeaders:ForwardedForHeaderName.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            var clientAddressHeader = configuration["ForwardedHeaders:ForwardedForHeaderName"];
            if (!string.IsNullOrWhiteSpace(clientAddressHeader))
            {
                options.ForwardedForHeaderName = clientAddressHeader;
            }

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
        // Responses hold no secrets or tokens, so compressing them over HTTPS gives nothing away (no BREACH target).
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
            options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/problem+json", "text/javascript", "image/svg+xml"]);
        });
        services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
        services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);

        services.AddScoped<ActorFilter>();
        services.AddHostedService<DemoRefreshService>();
        services.AddApiRateLimiting(configuration);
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
