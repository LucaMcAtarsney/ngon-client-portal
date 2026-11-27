using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

public class AuthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthEndpointsTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_is_anonymous_and_ok()
    {
        var response = await _factory.CreateClient().GetAsync("/health");
        response.EnsureSuccessStatusCode();
        Assert.Contains("ok", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_with_seeded_consultant_returns_token_and_role()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = ApiHelpers.ConsultantEmail, password = ApiHelpers.Password });

        response.EnsureSuccessStatusCode();
        var body = await response.ReadJsonAsync();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("token").GetString()));
        var roles = body.GetProperty("user").GetProperty("roles").EnumerateArray().Select(r => r.GetString());
        Assert.Contains("Consultant", roles);
    }

    [Fact]
    public async Task Login_with_wrong_password_is_unauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = ApiHelpers.ConsultantEmail, password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_requires_authentication()
    {
        var anon = await _factory.CreateClient().GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anon.StatusCode);

        var authed = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);
        var me = await authed.GetAsync("/api/auth/me");
        me.EnsureSuccessStatusCode();
        Assert.Equal(ApiHelpers.ClientEmail, (await me.ReadJsonAsync()).GetProperty("email").GetString());
    }

    [Fact]
    public async Task Register_creates_a_client_then_rejects_a_duplicate()
    {
        var client = _factory.CreateClient();
        var email = $"newuser-{Guid.NewGuid():N}@demo.com";
        var payload = new { email, password = ApiHelpers.Password, displayName = "New User", companyName = "Demo" };

        var first = await client.PostAsJsonAsync("/api/auth/register", payload);
        first.EnsureSuccessStatusCode();
        var roles = (await first.ReadJsonAsync()).GetProperty("user").GetProperty("roles")
            .EnumerateArray().Select(r => r.GetString());
        Assert.Contains("Client", roles);

        var second = await client.PostAsJsonAsync("/api/auth/register", payload);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }
}
