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
        Assert.Contains("camera=()", Header(response, "Permissions-Policy"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("br")]
    [InlineData("gzip")]
    public async Task Api_responses_are_compressed_when_the_client_accepts_it(string encoding)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/team");
        request.Headers.Add("Accept-Encoding", encoding);

        var response = await client.SendAsync(request);

        Assert.Equal(encoding, response.Content.Headers.ContentEncoding.Single());
    }

    [Fact]
    public async Task Api_responses_are_never_stored()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/tickets");

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    public async Task A_same_origin_content_security_policy_is_sent_outside_development(string environment, bool expected)
    {
        using var factory = new EnvironmentFactory(environment);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SecureHost });

        var policy = Header(await client.GetAsync("/api/tickets"), "Content-Security-Policy");

        Assert.Equal(expected, policy is not null);
        if (expected)
        {
            Assert.Contains("script-src 'self'", policy, StringComparison.Ordinal);
            Assert.Contains("frame-ancestors 'none'", policy, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", true)]
    public async Task Only_development_allows_the_vite_dev_server_origin(string environment, bool allowed)
    {
        using var factory = new EnvironmentFactory(environment);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = SecureHost });
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/tickets");
        preflight.Headers.Add("Origin", "http://localhost:5173");
        preflight.Headers.Add("Access-Control-Request-Method", "PATCH");

        var response = await client.SendAsync(preflight);

        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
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
