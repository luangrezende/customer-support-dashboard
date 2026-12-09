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

await app.Services.InitializeDatabaseAsync(reset: args.Contains("--reset-db"));

app.UseExceptionHandler();
app.UseCors(ApiServiceCollectionExtensions.CorsPolicy);
app.UseRateLimiter();

app.MapOpenApi();
app.MapScalarApiReference("/docs");
app.MapControllers();

await app.RunAsync();
