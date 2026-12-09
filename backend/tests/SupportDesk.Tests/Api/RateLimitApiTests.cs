using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SupportDesk.Tests.Api;

public sealed class RateLimitApiTests : IDisposable
{
    private static readonly Uri SecureHost = new("https://example.test");

    private readonly ApiFactory _factory = new();
    private readonly string _webRoot = Directory.CreateTempSubdirectory("supportdesk-web-").FullName;

    public void Dispose()
    {
        _factory.Dispose();
        Directory.Delete(_webRoot, recursive: true);
    }

    [Fact]
    public async Task A_read_over_the_budget_is_rejected_with_a_problem_and_a_retry_hint()
    {
        using var client = Limited(reads: 2);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/tickets")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/team")).StatusCode);
        var rejected = await client.GetAsync("/api/tickets/overview");

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        var retryAfter = rejected.Headers.RetryAfter?.Delta;
        Assert.True(retryAfter > TimeSpan.Zero && retryAfter <= TimeSpan.FromSeconds(60));

        var problem = await rejected.ReadAsync();
        Assert.Equal("RATE_LIMITED", (string?)problem["code"]);
        Assert.Equal(429, (int?)problem["status"]);
        Assert.Equal("/api/tickets/overview", (string?)problem["instance"]);
        Assert.Equal((int)retryAfter!.Value.TotalSeconds, (int?)problem["retryAfterSeconds"]);
        Assert.False(string.IsNullOrEmpty((string?)problem["traceId"]));
    }

    [Fact]
    public async Task Exhausting_the_write_budget_does_not_block_reads()
    {
        using var client = Limited(writes: 1);

        // An empty body fails validation (400) and still spends the permit.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/tickets", ApiClient.Json("{}"))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsync("/api/tickets", ApiClient.Json("{}"))).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/tickets")).StatusCode);
    }

    [Fact]
    public async Task Exhausting_the_read_budget_does_not_block_writes()
    {
        using var client = Limited(reads: 1);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/tickets")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/tickets")).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/tickets", ApiClient.Json("{}"))).StatusCode);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task Every_write_method_spends_the_write_budget(string method)
    {
        using var client = Limited(writes: 1);

        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/api/tickets/9999"))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/api/tickets/9999"))).StatusCode);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/")]
    [InlineData("/tickets/42")]
    [InlineData("/assets/index-abc123.js")]
    [InlineData("/apiary")]
    public async Task Paths_outside_the_api_are_never_limited(string path)
    {
        using var client = Limited(reads: 1, writes: 1, spa: true);

        for (var i = 0; i < 3; i++)
        {
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.GetAsync(path)).StatusCode);
        }
    }

    [Fact]
    public async Task Requests_outside_the_api_do_not_spend_the_api_budget()
    {
        using var client = Limited(reads: 1);

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/tickets")).StatusCode);
    }

    [Fact]
    public async Task The_assist_limit_still_applies_below_the_global_budget()
    {
        using var client = _factory
            .WithWebHostBuilder(builder => builder.UseSetting("Assist:RateLimit:PermitLimit", "1"))
            .CreateClient();
        const string body = """{"title":"Login broken","description":"Nobody can sign in."}""";

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/assist/triage", ApiClient.Json(body))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsync("/api/assist/triage", ApiClient.Json(body))).StatusCode);
    }

    [Fact]
    public async Task Clients_behind_the_proxy_are_told_apart_by_the_rightmost_forwarded_address()
    {
        using var factory = new EnvironmentFactory("Production", new Dictionary<string, string?>
        {
            ["ForwardedHeaders:TrustAllProxies"] = "true",
            ["RateLimiting:Reads:PermitLimit"] = "2",
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SecureHost });

        // The leftmost entry is client-supplied; only the one the edge appended (the rightmost) picks the budget.
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("203.0.113.9, 198.51.100.7")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("203.0.113.10, 198.51.100.7")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await GetAsync("203.0.113.11, 198.51.100.7")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("203.0.113.9, 198.51.100.8")).StatusCode);

        Task<HttpResponseMessage> GetAsync(string forwardedFor)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/tickets");
            request.Headers.Add("X-Forwarded-For", forwardedFor);
            return client.SendAsync(request);
        }
    }

    [Fact]
    public async Task Behind_an_edge_that_sets_x_real_ip_a_forged_forwarded_for_does_not_change_the_budget()
    {
        using var factory = new EnvironmentFactory("Production", new Dictionary<string, string?>
        {
            ["ForwardedHeaders:TrustAllProxies"] = "true",
            ["ForwardedHeaders:ForwardedForHeaderName"] = "X-Real-IP",
            ["RateLimiting:Reads:PermitLimit"] = "2",
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SecureHost });

        // The edge overwrites X-Real-IP but passes the client's X-Forwarded-For through, so only X-Real-IP may count.
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("198.51.100.7", "203.0.113.9")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("198.51.100.7", "203.0.113.10")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await GetAsync("198.51.100.7", "203.0.113.11")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("198.51.100.8", "203.0.113.9")).StatusCode);

        Task<HttpResponseMessage> GetAsync(string realIp, string forgedForwardedFor)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/tickets");
            request.Headers.Add("X-Real-IP", realIp);
            request.Headers.Add("X-Forwarded-For", forgedForwardedFor);
            return client.SendAsync(request);
        }
    }

    [Theory]
    [InlineData("RateLimiting:Reads:PermitLimit", "0")]
    [InlineData("RateLimiting:Reads:WindowSeconds", "0")]
    [InlineData("RateLimiting:Writes:PermitLimit", "-1")]
    [InlineData("RateLimiting:Writes:WindowSeconds", "0")]
    public void The_host_refuses_to_start_with_an_invalid_rate_limit(string key, string value)
    {
        using var factory = new ApiFactory().WithWebHostBuilder(builder => builder.UseSetting(key, value));

        var failure = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains(key, Describe(failure), StringComparison.Ordinal);
    }

    private HttpClient Limited(int reads = 1_000_000, int writes = 1_000_000, bool spa = false)
    {
        if (spa)
        {
            File.WriteAllText(Path.Combine(_webRoot, "index.html"), "<!doctype html><title>Support Desk</title>");
            Directory.CreateDirectory(Path.Combine(_webRoot, "assets"));
            File.WriteAllText(Path.Combine(_webRoot, "assets", "index-abc123.js"), "console.log('ok')");
        }

        return _factory
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("RateLimiting:Reads:PermitLimit", reads.ToString(CultureInfo.InvariantCulture));
                builder.UseSetting("RateLimiting:Writes:PermitLimit", writes.ToString(CultureInfo.InvariantCulture));
                if (spa)
                {
                    builder.UseWebRoot(_webRoot);
                }
            })
            .CreateClient();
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
