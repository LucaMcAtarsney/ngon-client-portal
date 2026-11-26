using System.Text;
using ClientPortal.Domain.Entities;
using ClientPortal.Infrastructure.Documents;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

public class DocumentServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly string _storageDir;
    private readonly DocumentService _service;

    private const string ClientA = "client-a";
    private const string ClientB = "client-b";
    private readonly Guid _projectA = Guid.NewGuid();
    private readonly Guid _projectB = Guid.NewGuid();

    public DocumentServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();

        _storageDir = Path.Combine(Path.GetTempPath(), "cp-tests-" + Guid.NewGuid().ToString("N"));
        var storage = new LocalFileStorage(Options.Create(new LocalFileStorageOptions { LocalPath = _storageDir }));
        _service = new DocumentService(_db, storage);

        _db.Users.AddRange(
            new ApplicationUser { Id = ClientA, UserName = "a@x.com", Email = "a@x.com", DisplayName = "Client A" },
            new ApplicationUser { Id = ClientB, UserName = "b@x.com", Email = "b@x.com", DisplayName = "Client B" });
        _db.Projects.AddRange(
            new Project { Id = _projectA, Name = "Portal", ClientUserId = ClientA },
            new Project { Id = _projectB, Name = "Migration", ClientUserId = ClientB });
        _db.SaveChanges();
    }

    private static Stream StreamOf(string text) => new MemoryStream(Encoding.UTF8.GetBytes(text));

    [Fact]
    public async Task Upload_persists_metadata_and_roundtrips_content()
    {
        var uploaded = await _service.UploadAsync(
            _projectA, StreamOf("hello world"), "notes.txt", "text/plain", ClientA, isConsultant: false);

        Assert.NotNull(uploaded);
        Assert.Equal("notes.txt", uploaded!.FileName);
        Assert.Equal("Client A", uploaded.UploadedByName);
        Assert.True(uploaded.SizeBytes > 0);

        var download = await _service.DownloadAsync(uploaded.Id, ClientA, isConsultant: false);
        Assert.NotNull(download);
        using var reader = new StreamReader(download!.Content);
        Assert.Equal("hello world", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task Client_cannot_upload_to_foreign_project()
    {
        var result = await _service.UploadAsync(
            _projectB, StreamOf("x"), "f.txt", "text/plain", ClientA, isConsultant: false);

        Assert.Null(result);
    }

    [Fact]
    public async Task Client_cannot_download_foreign_document()
    {
        var uploaded = await _service.UploadAsync(
            _projectB, StreamOf("secret"), "s.txt", "text/plain", ClientB, isConsultant: false);

        var asOtherClient = await _service.DownloadAsync(uploaded!.Id, ClientA, isConsultant: false);
        var asConsultant = await _service.DownloadAsync(uploaded.Id, "c", isConsultant: true);

        Assert.Null(asOtherClient);
        Assert.NotNull(asConsultant);
    }

    [Fact]
    public async Task GetForProject_returns_null_when_project_inaccessible()
    {
        var result = await _service.GetForProjectAsync(_projectB, ClientA, isConsultant: false);
        Assert.Null(result);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
        if (Directory.Exists(_storageDir))
            Directory.Delete(_storageDir, recursive: true);
    }
}
