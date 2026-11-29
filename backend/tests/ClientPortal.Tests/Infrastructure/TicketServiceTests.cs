using ClientPortal.Application.Common;
using ClientPortal.Application.Tickets;
using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Tickets;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

public class TicketServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;

    private const string ClientA = "client-a";
    private const string ClientB = "client-b";
    private const string Consultant = "consultant";
    private readonly Guid _projectA = Guid.NewGuid();
    private readonly Guid _projectB = Guid.NewGuid();

    public TicketServiceTests()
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
            new ApplicationUser { Id = ClientB, UserName = "b@x.com", Email = "b@x.com", DisplayName = "Client B" },
            new ApplicationUser { Id = Consultant, UserName = "c@x.com", Email = "c@x.com", DisplayName = "Casey Consultant" });

        _db.Projects.AddRange(
            new Project { Id = _projectA, Name = "Portal", ClientUserId = ClientA },
            new Project { Id = _projectB, Name = "Migration", ClientUserId = ClientB });

        _db.SupportTickets.Add(new SupportTicket
        {
            ProjectId = _projectA,
            Title = "Existing issue",
            CreatedByUserId = ClientA,
            Status = TicketStatus.Open
        });
        _db.SaveChanges();
    }

    private TicketService Service => new(_db);

    [Fact]
    public async Task Client_can_create_ticket_on_own_project()
    {
        var created = await Service.CreateAsync(
            new CreateTicketRequest { ProjectId = _projectA, Title = "New", Priority = "High" },
            ClientA, isConsultant: false);

        Assert.NotNull(created);
        Assert.Equal("High", created!.Priority);
        Assert.Equal("Open", created.Status);
        Assert.Equal("Client A", created.CreatedByName);
    }

    [Fact]
    public async Task Client_cannot_create_ticket_on_foreign_project()
    {
        var created = await Service.CreateAsync(
            new CreateTicketRequest { ProjectId = _projectB, Title = "Sneaky" },
            ClientA, isConsultant: false);

        Assert.Null(created);
    }

    [Fact]
    public async Task Client_only_lists_tickets_on_their_projects()
    {
        await Service.CreateAsync(new CreateTicketRequest { ProjectId = _projectB, Title = "B issue" }, Consultant, true);

        var forClientA = await Service.GetTicketsAsync(ClientA, isConsultant: false, new ListQuery());
        var forConsultant = await Service.GetTicketsAsync(Consultant, isConsultant: true, new ListQuery());

        Assert.All(forClientA.Items, t => Assert.Equal(_projectA, t.ProjectId));
        Assert.True(forConsultant.TotalCount >= forClientA.TotalCount + 1);
    }

    [Fact]
    public async Task Adding_comment_touches_updated_timestamp_and_resolves_author()
    {
        var ticket = _db.SupportTickets.First();
        var before = ticket.UpdatedAt;

        var comment = await Service.AddCommentAsync(ticket.Id, "Looking into it", Consultant, isConsultant: true);

        Assert.NotNull(comment);
        Assert.Equal("Casey Consultant", comment!.AuthorName);

        var detail = await Service.GetTicketAsync(ticket.Id, ClientA, isConsultant: false);
        Assert.NotNull(detail);
        Assert.Single(detail!.Comments);
        Assert.True(detail.Ticket.UpdatedAt >= before);
    }

    [Fact]
    public async Task Update_status_rejects_unknown_value()
    {
        var ticket = _db.SupportTickets.First();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Service.UpdateStatusAsync(ticket.Id, "Banana", Consultant, isConsultant: true));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
