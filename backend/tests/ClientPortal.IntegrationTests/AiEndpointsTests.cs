using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

/// <summary>AI endpoints through the pipeline, backed by the fake chat model.</summary>
public class AiEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AiEndpointsTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Status_reports_available_with_the_configured_model()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var status = await (await client.GetAsync("/api/ai/status")).ReadJsonAsync();

        Assert.True(status.GetProperty("available").GetBoolean());
    }

    [Fact]
    public async Task Suggest_priority_flows_through_the_fake_model()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var response = await client.PostAsJsonAsync("/api/ai/suggest-priority",
            new { title = "Checkout is down", description = "All customers see a 500 at payment." });

        response.EnsureSuccessStatusCode();
        Assert.Equal("High", (await response.ReadJsonAsync()).GetProperty("priority").GetString());
    }

    [Fact]
    public async Task Chat_rejects_an_oversized_conversation()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);
        var huge = new string('a', 5000);

        var response = await client.PostAsJsonAsync("/api/ai/chat",
            new { messages = new[] { new { role = "user", content = huge } } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Chat_streams_a_reply()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);

        var response = await client.PostAsJsonAsync("/api/ai/chat",
            new { messages = new[] { new { role = "user", content = "How do I raise a ticket?" } } });

        response.EnsureSuccessStatusCode();
        Assert.Contains("fake reply", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Ai_endpoints_require_authentication()
    {
        var response = await _factory.CreateClient().GetAsync("/api/ai/status");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
