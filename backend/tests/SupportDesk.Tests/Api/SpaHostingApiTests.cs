using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace SupportDesk.Tests.Api;

// The demo image copies the built UI into wwwroot; this factory stands in a minimal build for it.
public sealed class SpaHostingApiTests : IDisposable
{
    private const string IndexHtml = "<!doctype html><title>Support Desk</title><div id=\"app\"></div>";

    private readonly string _webRoot = Directory.CreateTempSubdirectory("supportdesk-web-").FullName;
    private readonly SpaFactory _factory;

    public SpaHostingApiTests()
    {
        File.WriteAllText(Path.Combine(_webRoot, "index.html"), IndexHtml);
        Directory.CreateDirectory(Path.Combine(_webRoot, "assets"));
        File.WriteAllText(Path.Combine(_webRoot, "assets", "index-abc123.js"), "console.log('ok')");
        _factory = new SpaFactory(_webRoot);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/tickets/42")]
    [InlineData("/attention")]
    public async Task App_routes_load_the_ui(string path)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("id=\"app\"", await response.Content.ReadAsStringAsync());
        Assert.True(response.Headers.CacheControl?.NoCache, "the page must be revalidated so a new build is picked up");
    }

    [Fact]
    public async Task Fingerprinted_assets_are_cached_for_a_year()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/assets/index-abc123.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl?.MaxAge);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task An_unknown_api_path_stays_a_problem_response()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/nope");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_method_an_api_route_does_not_support_is_still_405_next_to_the_ui()
    {
        using var client = _factory.CreateClient();

        var response = await client.PutAsync("/api/tickets/1", ApiClient.Json("{}"));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("METHOD_NOT_ALLOWED", (string?)(await response.ReadAsync())["code"]);
    }

    [Theory]
    [InlineData("POST", "/api/nope")]
    [InlineData("POST", "/tickets/42")]
    [InlineData("GET", "/missing.js")]
    public async Task Only_page_loads_fall_back_to_the_ui(string method, string path)
    {
        using var client = _factory.CreateClient();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task The_api_still_answers_next_to_the_ui()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/tickets")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task Without_a_built_ui_the_root_is_not_found()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/tickets/42")).StatusCode);
    }

    public void Dispose()
    {
        _factory.Dispose();
        Directory.Delete(_webRoot, recursive: true);
    }

    private sealed class SpaFactory(string webRoot) : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseWebRoot(webRoot);
        }
    }
}
