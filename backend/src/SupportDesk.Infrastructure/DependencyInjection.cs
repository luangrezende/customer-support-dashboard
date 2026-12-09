using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SupportDesk.Application.Assist;
using SupportDesk.Application.Team;
using SupportDesk.Application.Tickets;
using SupportDesk.Infrastructure.Assist;
using SupportDesk.Infrastructure.Persistence;
using SupportDesk.Infrastructure.Team;

namespace SupportDesk.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "SupportDesk";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration, string contentRootPath)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.Configure<SeedingOptions>(configuration.GetSection(SeedingOptions.SectionName));
        services.Configure<DemoRefreshOptions>(configuration.GetSection(DemoRefreshOptions.SectionName));

        services.AddDbContext<SupportDeskDbContext>(options =>
            options.UseSqlite(ResolveConnectionString(configuration, contentRootPath)));
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<DemoDataRefresher>();
        services.AddSingleton<ITeamDirectory, MockTeamDirectory>();

        return services.AddAssist(configuration);
    }

    // A relative database path is anchored to the content root, so the file does not depend on the launch directory.
    private static string ResolveConnectionString(IConfiguration configuration, string contentRootPath)
    {
        var builder = new SqliteConnectionStringBuilder(configuration.GetConnectionString(ConnectionStringName));
        builder.DataSource = Path.GetFullPath(builder.DataSource, contentRootPath);

        return builder.ConnectionString;
    }
}
