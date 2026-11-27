using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

/// <summary>
/// Proves the rate-limiting middleware is wired into the pipeline: exceeding the
/// default per-user AI limit (10/min) returns 429.
/// </summary>
public class RateLimitTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public RateLimitTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Ai_endpoint_returns_429_once_the_per_user_limit_is_exceeded()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 13; i++)
        {
            var response = await client.PostAsJsonAsync("/api/ai/suggest-priority",
                new { title = "x", description = "y" });
            statuses.Add(response.StatusCode);
        }

        Assert.Equal(10, statuses.Count(s => s == HttpStatusCode.OK));
        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
    }
}
