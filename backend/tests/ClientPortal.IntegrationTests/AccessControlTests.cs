using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

/// <summary>
/// Verifies authorization through the real pipeline: role policies and the
/// row-level scoping that keeps clients inside their own data.
/// </summary>
public class AccessControlTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AccessControlTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Clients_endpoint_is_consultant_only()
    {
        var asClient = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);
        var denied = await asClient.GetAsync("/api/clients");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        var asConsultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);
        var allowed = await asConsultant.GetAsync("/api/clients");
        allowed.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Client_sees_only_their_own_projects()
    {
        var asClient = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);

        var projects = await (await asClient.GetAsync("/api/projects")).ReadItemsAsync();

        Assert.True(projects.GetArrayLength() > 0);
        foreach (var p in projects.EnumerateArray())
            Assert.Equal("Jordan Client", p.GetProperty("clientName").GetString());
    }

    [Fact]
    public async Task Client_cannot_create_a_project()
    {
        var asClient = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);

        var response = await asClient.PostAsJsonAsync("/api/projects",
            new { name = "Sneaky", description = "", clientUserId = "x", startDate = "2026-01-01" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Consultant_sees_more_invoices_than_a_single_client()
    {
        var asConsultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);
        var asClient = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);

        var consultantInvoices = await (await asConsultant.GetAsync("/api/invoices")).ReadItemsAsync();
        var clientInvoices = await (await asClient.GetAsync("/api/invoices")).ReadItemsAsync();

        Assert.True(consultantInvoices.GetArrayLength() >= clientInvoices.GetArrayLength());
        Assert.True(clientInvoices.GetArrayLength() >= 1); // seeded invoice belongs to this client
    }
}
