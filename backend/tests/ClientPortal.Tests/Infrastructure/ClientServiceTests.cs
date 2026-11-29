using ClientPortal.Application.Common;
using ClientPortal.Application.Users;
using ClientPortal.Domain.Common;
using ClientPortal.Domain.Entities;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Projects;
using ClientPortal.Infrastructure.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

/// <summary>
/// Exercises ClientService against real Identity stores (in-memory SQLite), so
/// role assignment and the project-count join are covered end to end.
/// </summary>
public class ClientServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;
    private readonly AppDbContext _db;

    public ClientServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>(o => o.Password.RequiredLength = 8)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        _provider = services.BuildServiceProvider();
        _db = _provider.GetRequiredService<AppDbContext>();
        _db.Database.EnsureCreated();

        _provider.GetRequiredService<RoleManager<IdentityRole>>()
            .CreateAsync(new IdentityRole(Roles.Client)).GetAwaiter().GetResult();
    }

    private ClientService CreateService()
    {
        var userManager = _provider.GetRequiredService<UserManager<ApplicationUser>>();
        return new ClientService(userManager, _db, new ProjectService(_db));
    }

    [Fact]
    public async Task Create_then_list_assigns_role_and_shows_zero_projects()
    {
        var service = CreateService();

        var created = await service.CreateClientAsync(new CreateClientRequest
        {
            Email = "new@acme.com",
            DisplayName = "New Client",
            CompanyName = "Acme",
            Password = "Passw0rd!",
        });

        Assert.NotNull(created);
        Assert.Equal(0, created!.ProjectCount);

        var clients = await service.GetClientsAsync(new ListQuery());
        Assert.Single(clients.Items);
        Assert.Equal("Acme", clients.Items[0].CompanyName);
    }

    [Fact]
    public async Task Create_is_rejected_for_a_duplicate_email()
    {
        var service = CreateService();
        var request = new CreateClientRequest { Email = "dup@acme.com", DisplayName = "A", Password = "Passw0rd!" };

        Assert.NotNull(await service.CreateClientAsync(request));
        Assert.Null(await service.CreateClientAsync(request));
    }

    [Fact]
    public async Task Get_returns_the_clients_projects_and_count()
    {
        var service = CreateService();
        var created = await service.CreateClientAsync(new CreateClientRequest
        {
            Email = "c@acme.com", DisplayName = "C", Password = "Passw0rd!",
        });

        _db.Projects.AddRange(
            new Project { Name = "P1", ClientUserId = created!.Id },
            new Project { Name = "P2", ClientUserId = created.Id });
        await _db.SaveChangesAsync();

        var detail = await service.GetClientAsync(created.Id);

        Assert.NotNull(detail);
        Assert.Equal(2, detail!.Client.ProjectCount);
        Assert.Equal(2, detail.Projects.Count);
    }

    [Fact]
    public async Task Get_returns_null_for_an_unknown_id()
    {
        Assert.Null(await CreateService().GetClientAsync("does-not-exist"));
    }

    public void Dispose()
    {
        _db.Dispose();
        _provider.Dispose();
        _connection.Dispose();
    }
}
