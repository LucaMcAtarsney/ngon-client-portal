using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClientPortal.IntegrationTests;

/// <summary>Shared constants and small helpers for driving the API in tests.</summary>
public static class ApiHelpers
{
    public const string ConsultantEmail = "consultant@ngon.co.uk";
    public const string ClientEmail = "client@acme.com";
    public const string Password = "Passw0rd!";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Logs in and returns a client with the bearer token attached.</summary>
    public static async Task<HttpClient> AuthenticatedClientAsync(this CustomWebApplicationFactory factory, string email)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        response.EnsureSuccessStatusCode();

        var token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync(), Json);

    /// <summary>Reads the "items" array from a paged list response.</summary>
    public static async Task<JsonElement> ReadItemsAsync(this HttpResponseMessage response) =>
        (await response.ReadJsonAsync()).GetProperty("items");
}
