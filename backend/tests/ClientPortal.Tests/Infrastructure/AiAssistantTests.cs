using System.Runtime.CompilerServices;
using ClientPortal.Application.Common.Interfaces;
using ClientPortal.Domain.Entities;
using ClientPortal.Infrastructure.Ai;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

/// <summary>
/// Exercises AiAssistant with a fake chat model so prompt plumbing, access
/// control and response parsing are covered without a running Ollama.
/// </summary>
public class AiAssistantTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly FakeChatModel _chat = new();

    private const string ClientA = "client-a";
    private const string ClientB = "client-b";
    private readonly Guid _ticketA = Guid.NewGuid();

    public AiAssistantTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();

        var projectA = new Project { Name = "Portal", ClientUserId = ClientA };
        _db.Users.Add(new ApplicationUser { Id = ClientA, UserName = "a@x.com", Email = "a@x.com", DisplayName = "A" });
        _db.Projects.Add(projectA);
        _db.SupportTickets.Add(new SupportTicket
        {
            Id = _ticketA,
            ProjectId = projectA.Id,
            Title = "Login fails",
            Description = "500 on first attempt",
            CreatedByUserId = ClientA,
        });
        _db.SaveChanges();
    }

    private AiAssistant CreateAssistant() =>
        new(_chat, _db, Options.Create(new AiOptions { Model = "qwen2.5:1.5b" }));

    [Fact]
    public async Task Status_reflects_model_availability_and_name()
    {
        _chat.Available = true;
        var status = await CreateAssistant().GetStatusAsync();

        Assert.True(status.Available);
        Assert.Equal("qwen2.5:1.5b", status.Model);
    }

    [Fact]
    public async Task Ticket_summary_is_null_for_a_foreign_client()
    {
        var assistant = CreateAssistant();

        var asOwner = await assistant.StreamTicketSummaryAsync(_ticketA, ClientA, isConsultant: false);
        var asOther = await assistant.StreamTicketSummaryAsync(_ticketA, ClientB, isConsultant: false);

        Assert.NotNull(asOwner);
        Assert.Null(asOther);
    }

    [Fact]
    public async Task Suggest_priority_extracts_keyword_and_strips_redundant_label()
    {
        _chat.CompletionResponse = "High\nHigh - affects all customers at checkout";
        var suggestion = await CreateAssistant().SuggestPriorityAsync("Checkout down", "500 on pay");

        Assert.Equal("High", suggestion.Priority);
        Assert.StartsWith("Affects all customers", suggestion.Reason);
        Assert.DoesNotContain("High -", suggestion.Reason);
    }

    [Fact]
    public async Task Suggest_priority_defaults_to_medium_when_unclear()
    {
        _chat.CompletionResponse = "I am not sure about this one.";
        var suggestion = await CreateAssistant().SuggestPriorityAsync("x", "y");

        Assert.Equal("Medium", suggestion.Priority);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private sealed class FakeChatModel : IChatModel
    {
        public bool Available { get; set; } = true;
        public string CompletionResponse { get; set; } = "Medium\nRoutine request.";

        public Task<bool> IsAvailableAsync(CancellationToken ct = default) => Task.FromResult(Available);

        public Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken ct = default) =>
            Task.FromResult(CompletionResponse);

        public async IAsyncEnumerable<string> StreamAsync(
            string systemPrompt, string userPrompt, [EnumeratorCancellation] CancellationToken ct = default)
        {
            yield return "summary ";
            yield return "text";
            await Task.CompletedTask;
        }
    }
}
