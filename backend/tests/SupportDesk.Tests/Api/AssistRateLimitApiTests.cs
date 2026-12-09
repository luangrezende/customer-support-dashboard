using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace SupportDesk.Tests.Api;

public sealed class AssistRateLimitApiTests : IDisposable
{
    private const string Triage = """{"title":"Login broken","description":"Nobody can sign in."}""";

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task The_call_after_the_limit_is_rejected_with_a_problem_and_a_retry_hint()
    {
        using var client = Limited(2);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/assist/triage", ApiClient.Json(Triage))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/assist/triage", ApiClient.Json(Triage))).StatusCode);
        var rejected = await client.PostAsync("/api/assist/triage", ApiClient.Json(Triage));

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.True(rejected.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        Assert.Equal("RATE_LIMITED", (string?)(await rejected.ReadAsync())["code"]);
    }

    [Theory]
    [InlineData("/api/tickets/1/assist/summary")]
    [InlineData("/api/tickets/1/assist/reply")]
    public async Task The_ticket_assist_endpoints_share_the_limit(string path)
    {
        using var client = Limited(1);

        // The ticket does not exist: the first call is answered (404) and still spends the permit.
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync(path, null)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsync(path, null)).StatusCode);
    }

    [Fact]
    public async Task A_null_title_is_triaged_from_the_description()
    {
        using var client = Limited(5);

        var response = await client.PostAsync("/api/assist/triage", ApiClient.Json("""{"title":null,"description":"Nobody can sign in."}"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Other_endpoints_are_not_limited()
    {
        using var client = Limited(1);

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/tickets")).StatusCode);
        }
    }

    private HttpClient Limited(int permits) =>
        _factory
            .WithWebHostBuilder(builder => builder.UseSetting("Assist:RateLimit:PermitLimit", permits.ToString(CultureInfo.InvariantCulture)))
            .CreateClient();
}
