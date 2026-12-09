using SupportDesk.Api.Http;

namespace SupportDesk.Tests.Api;

public sealed class ApiRateLimitOptionsTests
{
    private static readonly ApiRateLimitOptionsValidator Validator = new();

    [Fact]
    public void The_defaults_are_valid_and_leave_reads_more_room_than_writes()
    {
        var options = new ApiRateLimitOptions();

        Assert.True(Validator.Validate(null, options).Succeeded);
        Assert.Equal((300, 60), (options.Reads.PermitLimit, options.Reads.WindowSeconds));
        Assert.Equal((60, 60), (options.Writes.PermitLimit, options.Writes.WindowSeconds));
    }

    [Theory]
    [MemberData(nameof(InvalidOptions))]
    public void Invalid_values_are_rejected(ApiRateLimitOptions options, string expectedKey)
    {
        var result = Validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, failure => failure.Contains(expectedKey, StringComparison.Ordinal));
    }

    public static TheoryData<ApiRateLimitOptions, string> InvalidOptions => new()
    {
        { new ApiRateLimitOptions { Reads = new RateLimitBudget { PermitLimit = 0, WindowSeconds = 60 } }, "RateLimiting:Reads:PermitLimit" },
        { new ApiRateLimitOptions { Reads = new RateLimitBudget { PermitLimit = 1, WindowSeconds = 0 } }, "RateLimiting:Reads:WindowSeconds" },
        { new ApiRateLimitOptions { Writes = new RateLimitBudget { PermitLimit = 0, WindowSeconds = 60 } }, "RateLimiting:Writes:PermitLimit" },
        { new ApiRateLimitOptions { Writes = new RateLimitBudget { PermitLimit = 1, WindowSeconds = -5 } }, "RateLimiting:Writes:WindowSeconds" },
    };
}
