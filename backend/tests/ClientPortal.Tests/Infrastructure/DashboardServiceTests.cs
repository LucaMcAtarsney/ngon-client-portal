using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Dashboard;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

public class DashboardServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;

    private const string ClientA = "client-a";
    private const string ClientB = "client-b";
    private readonly Guid _projectA = Guid.NewGuid();
    private readonly Guid _projectB = Guid.NewGuid();

    public DashboardServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        Seed();
    }

    private void Seed()
    {
        _db.Users.AddRange(
            new ApplicationUser { Id = ClientA, UserName = "a@x.com", Email = "a@x.com", DisplayName = "Client A" },
            new ApplicationUser { Id = ClientB, UserName = "b@x.com", Email = "b@x.com", DisplayName = "Client B" });

        _db.Projects.AddRange(
            new Project { Id = _projectA, Name = "Portal", ClientUserId = ClientA, Status = ProjectStatus.Active },
            new Project { Id = _projectB, Name = "Migration", ClientUserId = ClientB, Status = ProjectStatus.Planning });

        _db.SupportTickets.AddRange(
            new SupportTicket { ProjectId = _projectA, Title = "A open", CreatedByUserId = ClientA, Status = TicketStatus.Open },
            new SupportTicket { ProjectId = _projectA, Title = "A closed", CreatedByUserId = ClientA, Status = TicketStatus.Closed },
            new SupportTicket { ProjectId = _projectB, Title = "B open", CreatedByUserId = ClientB, Status = TicketStatus.Open });

        _db.Documents.Add(new Document
        {
            ProjectId = _projectA, FileName = "f.pdf", StorageKey = "k", UploadedByUserId = ClientA
        });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Consultant_summary_aggregates_across_all_clients()
    {
        var summary = await new DashboardService(_db).GetSummaryAsync("consultant", isConsultant: true);

        Assert.Equal(2, summary.TotalProjects);
        Assert.Equal(1, summary.ActiveProjects);
        Assert.Equal(2, summary.OpenTickets);   // one per project
        Assert.Equal(1, summary.TotalDocuments);
        Assert.Equal(3, summary.RecentTickets.Count);
    }

    [Fact]
    public async Task Client_summary_is_scoped_to_their_own_data()
    {
        var summary = await new DashboardService(_db).GetSummaryAsync(ClientA, isConsultant: false);

        Assert.Equal(1, summary.TotalProjects);
        Assert.Equal(1, summary.OpenTickets);    // closed ticket excluded
        Assert.Equal(1, summary.TotalDocuments);
        Assert.All(summary.RecentTickets, t => Assert.Equal("Portal", t.ProjectName));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
