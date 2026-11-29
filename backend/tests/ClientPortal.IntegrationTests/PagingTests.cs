using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

public class PagingTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public PagingTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task List_response_is_paged_with_totals()
    {
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var body = await (await consultant.GetAsync("/api/projects?page=1&pageSize=1")).ReadJsonAsync();

        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(1, body.GetProperty("pageSize").GetInt32());
        Assert.True(body.GetProperty("totalCount").GetInt32() >= 2);
        Assert.Equal(1, body.GetProperty("items").GetArrayLength()); // capped by pageSize
    }

    [Fact]
    public async Task Second_page_returns_different_items()
    {
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var p1 = (await (await consultant.GetAsync("/api/projects?page=1&pageSize=1")).ReadItemsAsync())
            .EnumerateArray().First().GetProperty("id").GetString();
        var p2 = (await (await consultant.GetAsync("/api/projects?page=2&pageSize=1")).ReadItemsAsync())
            .EnumerateArray().First().GetProperty("id").GetString();

        Assert.NotEqual(p1, p2);
    }

    [Fact]
    public async Task Search_filters_projects_by_name()
    {
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var items = await (await consultant.GetAsync("/api/projects?search=Migration")).ReadItemsAsync();

        Assert.True(items.GetArrayLength() >= 1);
        foreach (var p in items.EnumerateArray())
            Assert.Contains("Migration", p.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Status_filter_narrows_the_results()
    {
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var items = await (await consultant.GetAsync("/api/projects?status=Active")).ReadItemsAsync();

        foreach (var p in items.EnumerateArray())
            Assert.Equal("Active", p.GetProperty("status").GetString());
    }
}
