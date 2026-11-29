using ClientPortal.Application.Common;
using ClientPortal.Application.Invoices;
using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Invoices;
using ClientPortal.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

public class InvoiceServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;

    private const string ClientA = "client-a";
    private const string ClientB = "client-b";
    private readonly Guid _projectA = Guid.NewGuid();
    private readonly Guid _projectB = Guid.NewGuid();

    public InvoiceServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();

        _db.Users.AddRange(
            new ApplicationUser { Id = ClientA, UserName = "a@x.com", Email = "a@x.com", DisplayName = "Client A" },
            new ApplicationUser { Id = ClientB, UserName = "b@x.com", Email = "b@x.com", DisplayName = "Client B" });
        _db.Projects.AddRange(
            new Project { Id = _projectA, Name = "Portal", ClientUserId = ClientA },
            new Project { Id = _projectB, Name = "Migration", ClientUserId = ClientB });
        _db.SaveChanges();
    }

    private InvoiceService Service => new(_db);

    private CreateInvoiceRequest SampleRequest(Guid projectId, DateOnly due) => new()
    {
        ProjectId = projectId,
        DueDate = due,
        Lines = new[]
        {
            new CreateInvoiceLineRequest { Description = "Discovery", Quantity = 2, UnitPrice = 500 },
            new CreateInvoiceLineRequest { Description = "Build", Quantity = 1, UnitPrice = 1250 },
        },
    };

    [Fact]
    public async Task Create_sets_number_client_and_total_from_lines()
    {
        var created = await Service.CreateAsync(SampleRequest(_projectA, new DateOnly(2027, 1, 31)));

        Assert.NotNull(created);
        Assert.Equal("INV-0001", created!.Number);
        Assert.Equal(ClientA, created.ClientUserId);
        Assert.Equal("Client A", created.ClientName);
        Assert.Equal(2250m, created.Total); // 2*500 + 1*1250
        Assert.Equal("Draft", created.Status);
    }

    [Fact]
    public async Task Numbers_increment_sequentially()
    {
        await Service.CreateAsync(SampleRequest(_projectA, new DateOnly(2027, 1, 31)));
        var second = await Service.CreateAsync(SampleRequest(_projectB, new DateOnly(2027, 1, 31)));

        Assert.Equal("INV-0002", second!.Number);
    }

    [Fact]
    public async Task Client_sees_only_their_own_invoices()
    {
        await Service.CreateAsync(SampleRequest(_projectA, new DateOnly(2027, 1, 31)));
        await Service.CreateAsync(SampleRequest(_projectB, new DateOnly(2027, 1, 31)));

        var forA = await Service.GetInvoicesAsync(ClientA, isConsultant: false, new ListQuery());
        var forConsultant = await Service.GetInvoicesAsync("c", isConsultant: true, new ListQuery());

        Assert.Single(forA.Items);
        Assert.Equal(ClientA, forA.Items[0].ClientUserId);
        Assert.Equal(2, forConsultant.TotalCount);
    }

    [Fact]
    public async Task Sent_invoice_past_due_is_flagged_overdue()
    {
        var created = await Service.CreateAsync(SampleRequest(_projectA, new DateOnly(2000, 1, 1)));
        var sent = await Service.UpdateStatusAsync(created!.Id, "Sent");

        Assert.NotNull(sent);
        Assert.Equal("Sent", sent!.Status);
        Assert.True(sent.IsOverdue);
    }

    [Fact]
    public async Task Draft_past_due_is_not_overdue()
    {
        var created = await Service.CreateAsync(SampleRequest(_projectA, new DateOnly(2000, 1, 1)));
        Assert.False(created!.IsOverdue);
    }

    [Fact]
    public async Task Create_returns_null_for_unknown_project()
    {
        var result = await Service.CreateAsync(SampleRequest(Guid.NewGuid(), new DateOnly(2027, 1, 1)));
        Assert.Null(result);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
