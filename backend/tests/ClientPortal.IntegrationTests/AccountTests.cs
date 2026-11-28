using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

/// <summary>Account self-service: profile edit, change password, forgot/reset.</summary>
public class AccountTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AccountTests(CustomWebApplicationFactory factory) => _factory = factory;

    private async Task<(HttpClient client, string email)> RegisterAsync()
    {
        var client = _factory.CreateClient();
        var email = $"acct-{Guid.NewGuid():N}@demo.com";
        var reg = await client.PostAsJsonAsync("/api/auth/register",
            new { email, password = "Passw0rd!", displayName = "Account User" });
        var token = (await reg.ReadJsonAsync()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return (client, email);
    }

    [Fact]
    public async Task Profile_update_is_reflected_in_me()
    {
        var (client, _) = await RegisterAsync();

        var updated = await client.PutAsJsonAsync("/api/account/profile",
            new { displayName = "Renamed", companyName = "NewCo" });
        updated.EnsureSuccessStatusCode();

        var me = await (await client.GetAsync("/api/auth/me")).ReadJsonAsync();
        Assert.Equal("Renamed", me.GetProperty("displayName").GetString());
        Assert.Equal("NewCo", me.GetProperty("companyName").GetString());
    }

    [Fact]
    public async Task Change_password_then_login_with_the_new_one()
    {
        var (client, email) = await RegisterAsync();

        var change = await client.PostAsJsonAsync("/api/account/change-password",
            new { currentPassword = "Passw0rd!", newPassword = "Changed123!" });
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

        var anon = _factory.CreateClient();
        var login = await anon.PostAsJsonAsync("/api/auth/login", new { email, password = "Changed123!" });
        login.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Change_password_with_wrong_current_is_rejected()
    {
        var (client, _) = await RegisterAsync();

        var change = await client.PostAsJsonAsync("/api/account/change-password",
            new { currentPassword = "nope", newPassword = "Changed123!" });

        Assert.Equal(HttpStatusCode.BadRequest, change.StatusCode);
    }

    [Fact]
    public async Task Forgot_then_reset_password_lets_the_user_sign_in()
    {
        var (_, email) = await RegisterAsync();
        var anon = _factory.CreateClient();

        var forgot = await anon.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        forgot.EnsureSuccessStatusCode();
        var token = (await forgot.ReadJsonAsync()).GetProperty("resetToken").GetString();
        Assert.False(string.IsNullOrEmpty(token));

        var reset = await anon.PostAsJsonAsync("/api/auth/reset-password",
            new { email, token, newPassword = "Reset9999!" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var login = await anon.PostAsJsonAsync("/api/auth/login", new { email, password = "Reset9999!" });
        login.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Forgot_password_for_unknown_email_still_returns_ok()
    {
        var anon = _factory.CreateClient();
        var forgot = await anon.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@nowhere.com" });
        forgot.EnsureSuccessStatusCode(); // never reveals whether the account exists
    }
}
