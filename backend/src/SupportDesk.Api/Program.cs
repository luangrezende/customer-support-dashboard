using Scalar.AspNetCore;
using SupportDesk.Api;
using SupportDesk.Application;
using SupportDesk.Infrastructure;
using SupportDesk.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration, builder.Environment.ContentRootPath)
    .AddApi(builder.Configuration);

var app = builder.Build();

var resetRequested = args.Contains("--reset-db") || app.Configuration.GetValue<bool>("Seeding:ResetOnStart");
StartupGuards.EnsureResetAllowed(app.Environment.IsDevelopment(), resetRequested);

await app.Services.InitializeDatabaseAsync(reset: resetRequested);

app.UseExceptionHandler();
app.UseCors(ApiServiceCollectionExtensions.CorsPolicy);
app.UseRateLimiter();

app.MapOpenApi();
app.MapScalarApiReference("/docs");
app.MapControllers();

await app.RunAsync();
