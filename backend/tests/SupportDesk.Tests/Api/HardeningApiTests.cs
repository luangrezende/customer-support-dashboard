using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SupportDesk.Tests.Api;

public sealed class HardeningApiTests
{
    private static readonly Uri SecureHost = new("https://example.test");

    [Theory]
    [InlineData("/api/tickets")]
    [InlineData("/api/tickets/9999")]
    [InlineData("/api/nope")]
    public async Task Every_response_carries_the_security_headers(string path)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
        Assert.Equal("no-referrer", Header(response, "Referrer-Policy"));
    }

    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task The_api_description_is_served_only_in_development(string environment, HttpStatusCode expected)
    {
        using var factory = new EnvironmentFactory(environment);
        using var client = factory.CreateClient();

        Assert.Equal(expected, (await client.GetAsync("/openapi/v1.json")).StatusCode);
        Assert.Equal(expected, (await client.GetAsync("/docs")).StatusCode);
    }

    [Fact]
    public async Task Production_sends_hsts_over_https()
    {
        using var factory = new EnvironmentFactory("Production");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SecureHost });

        var response = await client.GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(Header(response, "Strict-Transport-Security"));
    }

    [Fact]
    public async Task Development_does_not_send_hsts()
    {
        using var factory = new EnvironmentFactory("Development");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SecureHost });

        Assert.Null(Header(await client.GetAsync("/api/tickets"), "Strict-Transport-Security"));
    }

    [Fact]
    public async Task Production_redirects_http_to_https()
    {
        using var factory = new EnvironmentFactory("Production", new Dictionary<string, string?> { ["HTTPS_PORT"] = "443" });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://example.test"),
            AllowAutoRedirect = false,
        });

        var response = await client.GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.StartsWith("https://example.test", response.Headers.Location?.ToString(), StringComparison.Ordinal);
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.Single() : null;
}
