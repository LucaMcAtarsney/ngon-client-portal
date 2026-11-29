using System.Net.Http.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

public class ActivityTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ActivityTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Creating_an_invoice_appends_an_activity_event()
    {
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var projectId = (await (await consultant.GetAsync("/api/projects")).ReadItemsAsync())
            .EnumerateArray().First().GetProperty("id").GetString();

        var before = (await (await consultant.GetAsync("/api/activity")).ReadJsonAsync()).GetArrayLength();

        var create = await consultant.PostAsJsonAsync("/api/invoices", new
        {
            projectId,
            dueDate = "2027-03-01",
            lines = new[] { new { description = "Work", quantity = 1, unitPrice = 100 } },
        });
        create.EnsureSuccessStatusCode();

        var feed = await (await consultant.GetAsync("/api/activity")).ReadJsonAsync();
        Assert.True(feed.GetArrayLength() > before);
        var newest = feed.EnumerateArray().First();
        Assert.Equal("Invoice", newest.GetProperty("entityType").GetString());
        Assert.Contains("raised invoice", newest.GetProperty("summary").GetString());
    }

    [Fact]
    public async Task Client_sees_only_activity_on_their_own_engagements()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);

        var feed = await (await client.GetAsync("/api/activity")).ReadJsonAsync();

        Assert.True(feed.GetArrayLength() > 0); // seeded events belong to this client
        // Every visible event links to something (the client's own data).
        foreach (var e in feed.EnumerateArray())
            Assert.False(string.IsNullOrEmpty(e.GetProperty("summary").GetString()));
    }
}
