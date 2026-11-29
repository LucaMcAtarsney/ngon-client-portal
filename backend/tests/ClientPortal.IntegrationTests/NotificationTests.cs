using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

public class NotificationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public NotificationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Raising_a_ticket_notifies_consultants()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var before = (await (await consultant.GetAsync("/api/notifications/unread-count")).ReadJsonAsync())
            .GetProperty("count").GetInt32();

        var projectId = (await (await client.GetAsync("/api/projects")).ReadItemsAsync())
            .EnumerateArray().First().GetProperty("id").GetString();
        var create = await client.PostAsJsonAsync("/api/tickets",
            new { projectId, title = "Notify me", description = "x", priority = "Low" });
        create.EnsureSuccessStatusCode();

        var after = (await (await consultant.GetAsync("/api/notifications/unread-count")).ReadJsonAsync())
            .GetProperty("count").GetInt32();
        Assert.True(after > before);

        var feed = await (await consultant.GetAsync("/api/notifications")).ReadJsonAsync();
        Assert.Contains(feed.EnumerateArray(), n => n.GetProperty("message").GetString()!.Contains("Notify me"));
    }

    [Fact]
    public async Task Marking_read_decrements_the_unread_count()
    {
        // The seeded client has an unread "New invoice" notification.
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);

        var feed = await (await client.GetAsync("/api/notifications")).ReadJsonAsync();
        var unreadId = feed.EnumerateArray()
            .First(n => !n.GetProperty("isRead").GetBoolean())
            .GetProperty("id").GetString();

        var before = (await (await client.GetAsync("/api/notifications/unread-count")).ReadJsonAsync())
            .GetProperty("count").GetInt32();

        var read = await client.PostAsync($"/api/notifications/{unreadId}/read", null);
        Assert.Equal(HttpStatusCode.NoContent, read.StatusCode);

        var after = (await (await client.GetAsync("/api/notifications/unread-count")).ReadJsonAsync())
            .GetProperty("count").GetInt32();
        Assert.Equal(before - 1, after);
    }

    [Fact]
    public async Task A_user_only_sees_their_own_notifications()
    {
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        // The seeded "New invoice" notification belongs to the client, not the consultant.
        var feed = await (await consultant.GetAsync("/api/notifications")).ReadJsonAsync();
        Assert.DoesNotContain(feed.EnumerateArray(),
            n => n.GetProperty("message").GetString() == "New invoice INV-0001");
    }
}
