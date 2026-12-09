using Microsoft.AspNetCore.Hosting;
using SupportDesk.Infrastructure.Assist;

namespace SupportDesk.Tests.Api;

public sealed class AssistOptionsTests
{
    private static readonly AssistOptionsValidator Validator = new();

    [Fact]
    public void The_defaults_are_valid()
    {
        Assert.True(Validator.Validate(null, new AssistOptions()).Succeeded);
    }

    [Theory]
    [MemberData(nameof(InvalidOptions))]
    public void Invalid_values_are_rejected(AssistOptions options, string expectedKey)
    {
        var result = Validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, failure => failure.Contains(expectedKey, StringComparison.Ordinal));
    }

    public static TheoryData<AssistOptions, string> InvalidOptions => new()
    {
        { new AssistOptions { Model = " " }, "Assist:Model" },
        { new AssistOptions { TimeoutSeconds = 0 }, "Assist:TimeoutSeconds" },
        { new AssistOptions { TimeoutSeconds = 121 }, "Assist:TimeoutSeconds" },
        { new AssistOptions { RateLimit = new AssistRateLimitOptions { PermitLimit = 0 } }, "PermitLimit" },
        { new AssistOptions { RateLimit = new AssistRateLimitOptions { WindowSeconds = 0 } }, "WindowSeconds" },
        { new AssistOptions { RateLimit = new AssistRateLimitOptions { QueueLimit = -1 } }, "QueueLimit" },
    };

    [Fact]
    public void The_host_refuses_to_start_with_an_invalid_value()
    {
        using var factory = new ApiFactory().WithWebHostBuilder(builder => builder.UseSetting("Assist:TimeoutSeconds", "0"));

        var failure = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("Assist:TimeoutSeconds", Describe(failure), StringComparison.Ordinal);
    }

    private static string Describe(Exception exception) =>
        string.Join(" | ", Flatten(exception).Select(e => e.Message));

    private static IEnumerable<Exception> Flatten(Exception? exception)
    {
        for (; exception is not null; exception = exception.InnerException)
        {
            yield return exception;
        }
    }
}
