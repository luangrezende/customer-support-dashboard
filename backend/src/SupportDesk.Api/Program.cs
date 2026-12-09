using Scalar.AspNetCore;
using SupportDesk.Api;
using SupportDesk.Api.Http;
using SupportDesk.Application;
using SupportDesk.Infrastructure;
using SupportDesk.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Request bodies are small JSON documents; anything larger is refused before it is read.
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.Limits.MaxRequestBodySize = ApiServiceCollectionExtensions.MaxRequestBodyBytes;
    kestrel.AddServerHeader = false;
});

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration, builder.Environment.ContentRootPath)
    .AddApi(builder.Configuration);

var app = builder.Build();

var resetRequested = args.Contains("--reset-db") || app.Configuration.GetValue<bool>("Seeding:ResetOnStart");
StartupGuards.EnsureResetAllowed(app.Environment.IsDevelopment(), resetRequested);

await app.Services.InitializeDatabaseAsync(reset: resetRequested);

app.UseSecurityHeaders(app.Environment.IsDevelopment());

if (!app.Environment.IsDevelopment())
{
    app.UseForwardedHeaders();
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseResponseCompression();
app.UseExceptionHandler();
// Unmatched routes and 405s have no body of their own; this gives them the same problem+json shape as the rest.
app.UseStatusCodePages();
app.UseCors(ApiServiceCollectionExtensions.CorsPolicy);
app.UseRateLimiter();

// The API description and its explorer are a development aid, not part of the deployed surface.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/docs");
}

app.MapHealthChecks("/health");
app.MapControllers();

// A deployment that ships the built UI in wwwroot serves it from the same origin; in development Vite serves it.
if (app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists)
{
    app.UseSpaHosting();
}

await app.RunAsync();
