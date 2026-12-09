using Microsoft.Extensions.Options;

namespace SupportDesk.Api.Http;

// Every route under /api shares these budgets per client address; reads and writes are counted separately.
public sealed class ApiRateLimitOptions
{
    public const string SectionName = "RateLimiting";

    // The UI refreshes every minute and a click fans out into a few GETs, so reads get the larger budget.
    public RateLimitBudget Reads { get; init; } = new() { PermitLimit = 300, WindowSeconds = 60 };

    public RateLimitBudget Writes { get; init; } = new() { PermitLimit = 60, WindowSeconds = 60 };
}

public sealed class RateLimitBudget
{
    public int PermitLimit { get; init; }

    public int WindowSeconds { get; init; }
}

public sealed class ApiRateLimitOptionsValidator : IValidateOptions<ApiRateLimitOptions>
{
    public ValidateOptionsResult Validate(string? name, ApiRateLimitOptions options)
    {
        var failures = new List<string>();
        Check("Reads", options.Reads);
        Check("Writes", options.Writes);

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);

        void Check(string budget, RateLimitBudget value)
        {
            if (value.PermitLimit < 1)
            {
                failures.Add($"RateLimiting:{budget}:PermitLimit must be greater than 0.");
            }

            if (value.WindowSeconds < 1)
            {
                failures.Add($"RateLimiting:{budget}:WindowSeconds must be greater than 0.");
            }
        }
    }
}
