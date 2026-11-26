using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClientPortal.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by the EF Core CLI (migrations/scaffolding) so the
/// tooling can construct the context without booting the full web host.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=clientportal.db")
            .Options;

        return new AppDbContext(options);
    }
}
