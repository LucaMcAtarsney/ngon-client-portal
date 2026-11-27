using System.Runtime.CompilerServices;
using ClientPortal.Application.Ai;
using ClientPortal.Application.Common.Interfaces;
using ClientPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClientPortal.IntegrationTests;

/// <summary>
/// Boots the real API in-process against a private in-memory SQLite database and
/// a fake chat model, so tests exercise the full middleware pipeline (auth,
/// policies, rate limiting, model binding) without Ollama or a shared database.
///
/// The database and chat model are swapped in <c>ConfigureTestServices</c>, which
/// runs after the app's own registrations — the reliable override point. JWT and
/// rate-limit settings are left at their real defaults (the dev signing key is
/// used consistently for both issuing and validating, so tokens verify).
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    // A single kept-open connection keeps the in-memory database alive for the
    // lifetime of the factory.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    static CustomWebApplicationFactory()
    {
        // Tests log in many times from the same (loopback) IP; relax the per-IP
        // auth throttle so that doesn't trip. The AI limit stays at its default
        // so the rate-limit test still exercises real throttling. Read from the
        // environment at host-build time (config overrides land too late here).
        Environment.SetEnvironmentVariable("RateLimit__AuthPerMinute", "1000");
    }

    public CustomWebApplicationFactory() => _connection.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" (not Development) so the HTTPS redirect stays off for the test
        // server; seeding is gated on SeedOnStartup config, so demo data still loads.
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            // Replace the configured (file-based) context with our in-memory one.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));

            // Swap the Ollama-backed model for a deterministic fake.
            services.RemoveAll<IChatModel>();
            services.AddSingleton<IChatModel, FakeChatModel>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }

    private sealed class FakeChatModel : IChatModel
    {
        public Task<bool> IsAvailableAsync(CancellationToken ct = default) => Task.FromResult(true);

        public Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken ct = default) =>
            Task.FromResult("High\nSignificant customer impact.");

        public async IAsyncEnumerable<string> StreamAsync(
            string systemPrompt, string userPrompt, [EnumeratorCancellation] CancellationToken ct = default)
        {
            yield return "fake ";
            yield return "stream";
            await Task.CompletedTask;
        }

        public async IAsyncEnumerable<string> StreamChatAsync(
            IReadOnlyList<ChatMessage> messages, [EnumeratorCancellation] CancellationToken ct = default)
        {
            yield return "fake reply";
            await Task.CompletedTask;
        }
    }
}
