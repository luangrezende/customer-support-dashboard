using Anthropic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Assist;

namespace SupportDesk.Infrastructure.Assist;

internal static class AssistServiceCollectionExtensions
{
    private const string ApiKeyVariable = "ANTHROPIC_API_KEY";

    public static IServiceCollection AddAssist(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(AssistOptions.SectionName).Get<AssistOptions>() ?? new AssistOptions();
        var apiKey = configuration[ApiKeyVariable];
        var hasKey = !string.IsNullOrWhiteSpace(apiKey);

        if (options.Mode == AssistMode.Model && !hasKey)
        {
            throw new InvalidOperationException($"Assist:Mode is 'Model' but {ApiKeyVariable} is not set.");
        }

        services.AddOptions<AssistOptions>().Bind(configuration.GetSection(AssistOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<AssistOptions>, AssistOptionsValidator>();
        services.AddSingleton<RulesAssistant>();

        if (options.Mode == AssistMode.Rules || !hasKey)
        {
            return services.AddSingleton<IAssistant>(sp => sp.GetRequiredService<RulesAssistant>());
        }

        services.AddSingleton<IAnthropicClient>(_ => new AnthropicClient
        {
            ApiKey = apiKey,
            Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds),
            // A retry would blow the end-to-end deadline; the rules assistant is the second attempt.
            MaxRetries = 0,
        });
        services.AddSingleton<ModelAssistant>();

        return services.AddSingleton<IAssistant>(sp => new FallbackAssistant(
            sp.GetRequiredService<ModelAssistant>(),
            sp.GetRequiredService<RulesAssistant>(),
            sp.GetRequiredService<ILogger<FallbackAssistant>>()));
    }
}
