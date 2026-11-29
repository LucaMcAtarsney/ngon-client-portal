using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ClientPortal.IntegrationTests;

public class OrganizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public OrganizationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task A_colleague_in_the_same_organisation_sees_the_shared_engagements()
    {
        // casey@acme.com owns no projects, but shares the Acme organisation with
        // the seeded client who does — so they see Acme's engagements.
        var colleague = await _factory.AuthenticatedClientAsync("casey@acme.com");

        var projects = await (await colleague.GetAsync("/api/projects")).ReadItemsAsync();
        var invoices = await (await colleague.GetAsync("/api/invoices")).ReadItemsAsync();

        Assert.True(projects.GetArrayLength() >= 2);
        Assert.True(invoices.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Organisations_endpoint_lists_contacts_and_project_counts()
    {
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var orgs = await (await consultant.GetAsync("/api/organizations")).ReadItemsAsync();
        var acme = orgs.EnumerateArray().First(o => o.GetProperty("name").GetString() == "Acme Ltd");

        Assert.Equal(2, acme.GetProperty("contactCount").GetInt32());
        Assert.True(acme.GetProperty("projectCount").GetInt32() >= 2);
    }

    [Fact]
    public async Task Create_organisation_then_add_a_contact_to_it()
    {
        var consultant = await _factory.AuthenticatedClientAsync(ApiHelpers.ConsultantEmail);

        var created = await consultant.PostAsJsonAsync("/api/organizations", new { name = "Globex" });
        created.EnsureSuccessStatusCode();
        var orgId = (await created.ReadJsonAsync()).GetProperty("id").GetString();

        var addContact = await consultant.PostAsJsonAsync("/api/clients", new
        {
            email = $"contact-{Guid.NewGuid():N}@globex.com",
            displayName = "Globex Contact",
            password = "Passw0rd!",
            organizationId = orgId,
        });
        addContact.EnsureSuccessStatusCode();

        var detail = await (await consultant.GetAsync($"/api/organizations/{orgId}")).ReadJsonAsync();
        Assert.Equal(1, detail.GetProperty("contacts").GetArrayLength());
    }

    [Fact]
    public async Task Organisations_are_consultant_only()
    {
        var client = await _factory.AuthenticatedClientAsync(ApiHelpers.ClientEmail);
        var denied = await client.GetAsync("/api/organizations");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }
}
