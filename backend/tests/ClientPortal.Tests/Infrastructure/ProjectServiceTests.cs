using ClientPortal.Application.Common;
using ClientPortal.Application.Projects;
using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Projects;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

/// <summary>
/// Exercises ProjectService against a real (in-memory SQLite) database so the
/// EF configuration and access-control filtering are covered end to end.
/// </summary>
public class ProjectServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;

    private const string ClientA = "client-a";
    private const string ClientB = "client-b";

    public ProjectServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        Seed();
    }

    private void Seed()
    {
        _db.Users.AddRange(
            new ApplicationUser { Id = ClientA, UserName = "a@x.com", Email = "a@x.com", DisplayName = "Client A" },
            new ApplicationUser { Id = ClientB, UserName = "b@x.com", Email = "b@x.com", DisplayName = "Client B" });

        _db.Projects.AddRange(
            new Project { Name = "A-1", ClientUserId = ClientA, Status = ProjectStatus.Active },
            new Project { Name = "A-2", ClientUserId = ClientA, Status = ProjectStatus.Planning },
            new Project { Name = "B-1", ClientUserId = ClientB, Status = ProjectStatus.Active });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Consultant_sees_all_projects()
    {
        var service = new ProjectService(_db);

        var result = await service.GetProjectsAsync("any-consultant", isConsultant: true, new ListQuery());

        Assert.Equal(3, result.TotalCount);
    }

    [Fact]
    public async Task Client_sees_only_their_own_projects_with_client_name()
    {
        var service = new ProjectService(_db);

        var result = await service.GetProjectsAsync(ClientA, isConsultant: false, new ListQuery());

        Assert.Equal(2, result.TotalCount);
        Assert.All(result.Items, p => Assert.Equal("Client A", p.ClientName));
    }

    [Fact]
    public async Task Client_cannot_read_another_clients_project()
    {
        var service = new ProjectService(_db);
        var foreignProject = _db.Projects.First(p => p.ClientUserId == ClientB);

        var asClient = await service.GetProjectAsync(foreignProject.Id, ClientA, isConsultant: false);
        var asConsultant = await service.GetProjectAsync(foreignProject.Id, "c", isConsultant: true);

        Assert.Null(asClient);
        Assert.NotNull(asConsultant);
    }

    [Fact]
    public async Task Create_defaults_to_planning_status()
    {
        var service = new ProjectService(_db);

        var created = await service.CreateAsync(new CreateProjectRequest
        {
            Name = "New Engagement",
            ClientUserId = ClientA,
            StartDate = new DateOnly(2026, 11, 1)
        });

        Assert.Equal(nameof(ProjectStatus.Planning), created.Status);
        Assert.Equal("Client A", created.ClientName);
    }

    [Fact]
    public async Task Update_changes_status_and_rejects_unknown_status()
    {
        var service = new ProjectService(_db);
        var project = _db.Projects.First(p => p.Name == "A-2");

        var updated = await service.UpdateAsync(project.Id, new UpdateProjectRequest
        {
            Name = "A-2 renamed",
            Status = "Completed"
        });

        Assert.NotNull(updated);
        Assert.Equal("Completed", updated!.Status);
        Assert.Equal("A-2 renamed", updated.Name);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateAsync(project.Id, new UpdateProjectRequest { Name = "x", Status = "Nope" }));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
