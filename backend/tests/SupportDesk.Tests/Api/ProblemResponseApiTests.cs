using System.Net;

namespace SupportDesk.Tests.Api;

public sealed class ProblemResponseApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ProblemResponseApiTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Theory]
    [InlineData("/api/tickets/abc")]
    [InlineData("/api/nope")]
    public async Task Unmatched_routes_answer_404_as_problem_json(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(404, (int)(await response.ReadAsync())["status"]!);
    }

    [Fact]
    public async Task A_method_that_is_not_allowed_answers_405_as_problem_json()
    {
        var response = await _client.PutAsync("/api/tickets", ApiClient.Json("{}"));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task The_health_endpoint_reports_a_reachable_database()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
