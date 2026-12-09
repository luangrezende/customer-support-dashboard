using Microsoft.Extensions.Options;

namespace SupportDesk.Infrastructure.Assist;

public sealed class AssistOptionsValidator : IValidateOptions<AssistOptions>
{
    public const int MaxTimeoutSeconds = 120;

    public ValidateOptionsResult Validate(string? name, AssistOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Model))
        {
            failures.Add("Assist:Model must not be empty.");
        }

        if (options.TimeoutSeconds is < 1 or > MaxTimeoutSeconds)
        {
            failures.Add($"Assist:TimeoutSeconds must be between 1 and {MaxTimeoutSeconds}.");
        }

        if (options.RateLimit.PermitLimit < 1)
        {
            failures.Add("Assist:RateLimit:PermitLimit must be greater than 0.");
        }

        if (options.RateLimit.WindowSeconds < 1)
        {
            failures.Add("Assist:RateLimit:WindowSeconds must be greater than 0.");
        }

        if (options.RateLimit.QueueLimit < 0)
        {
            failures.Add("Assist:RateLimit:QueueLimit must not be negative.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
