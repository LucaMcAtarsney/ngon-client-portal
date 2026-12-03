using ClientPortal.Domain.Common;
using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClientPortal.Infrastructure.Persistence;

/// <summary>
/// Applies pending migrations and seeds roles, demo accounts and sample data so
/// the portal is explorable immediately after a clone. Idempotent: safe to run
/// on every startup.
/// </summary>
public static class DbSeeder
{
    public const string DemoConsultantEmail = "consultant@ngon.co.uk";
    public const string DemoClientEmail = "client@acme.com";
    public const string DemoPassword = "Passw0rd!";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        var db = sp.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var consultant = await EnsureUserAsync(
            userManager, DemoConsultantEmail, "Alex Consultant", company: null, Roles.Consultant);

        var client = await EnsureUserAsync(
            userManager, DemoClientEmail, "Jordan Client", company: "Acme Ltd", Roles.Client);

        if (await db.Projects.AnyAsync())
            return;

        // An organisation grouping two Acme contacts — both see Acme's engagements.
        var acme = new Organization { Name = "Acme Ltd" };
        db.Organizations.Add(acme);
        await db.SaveChangesAsync();

        client.OrganizationId = acme.Id;
        await userManager.UpdateAsync(client);

        var colleague = await EnsureUserAsync(
            userManager, "casey@acme.com", "Casey Acme", company: "Acme Ltd", Roles.Client);
        colleague.OrganizationId = acme.Id;
        await userManager.UpdateAsync(colleague);

        var website = new Project
        {
            Name = "Acme Customer Portal",
            Description = "Greenfield customer self-service portal built on the Azure stack.",
            Status = ProjectStatus.Active,
            ClientUserId = client.Id,
            StartDate = new DateOnly(2026, 9, 1),
            TargetEndDate = new DateOnly(2027, 2, 28)
        };

        var migration = new Project
        {
            Name = "Dynamics 365 CE Migration",
            Description = "Migrate legacy CRM data into Dynamics 365 Customer Engagement.",
            Status = ProjectStatus.Planning,
            ClientUserId = client.Id,
            StartDate = new DateOnly(2027, 1, 15)
        };

        var now = DateTimeOffset.UtcNow;

        // --- Documents ---
        website.Documents.Add(new Document { FileName = "statement-of-work.pdf", ContentType = "application/pdf", SizeBytes = 184_320, StorageKey = "seed/statement-of-work.pdf", UploadedByUserId = consultant.Id, CreatedAt = now.AddDays(-28) });
        website.Documents.Add(new Document { FileName = "architecture-overview.pdf", ContentType = "application/pdf", SizeBytes = 421_900, StorageKey = "seed/architecture-overview.pdf", UploadedByUserId = consultant.Id, CreatedAt = now.AddDays(-21) });
        website.Documents.Add(new Document { FileName = "brand-assets.zip", ContentType = "application/zip", SizeBytes = 2_310_144, StorageKey = "seed/brand-assets.zip", UploadedByUserId = client.Id, CreatedAt = now.AddDays(-19) });
        migration.Documents.Add(new Document { FileName = "legacy-crm-field-mapping.xlsx", ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", SizeBytes = 73_728, StorageKey = "seed/legacy-crm-field-mapping.xlsx", UploadedByUserId = consultant.Id, CreatedAt = now.AddDays(-4) });

        // --- Support tickets with realistic conversations ---
        var ssoTicket = new SupportTicket
        {
            Title = "SSO login returns 500 on first attempt",
            Description = "Occasionally the first login after a deployment fails with a 500; the second attempt succeeds. Looks timing-related.",
            Status = TicketStatus.InProgress, Priority = TicketPriority.High, CreatedByUserId = client.Id,
            CreatedAt = now.AddDays(-5), UpdatedAt = now.AddHours(-6),
        };
        ssoTicket.Comments.Add(new TicketComment { AuthorUserId = consultant.Id, Body = "Thanks for flagging — looks like a cold-start on the token cache. Investigating.", CreatedAt = now.AddDays(-5).AddHours(2) });
        ssoTicket.Comments.Add(new TicketComment { AuthorUserId = client.Id, Body = "Appreciated. It only seems to happen right after a deploy — does that help narrow it down?", CreatedAt = now.AddDays(-4) });
        ssoTicket.Comments.Add(new TicketComment { AuthorUserId = consultant.Id, Body = "It does. We're adding a warm-up ping on startup so the cache is primed before the first request. Fix is in review and should ship this week.", CreatedAt = now.AddHours(-6) });

        var exportTicket = new SupportTicket
        {
            Title = "CSV export times out on large datasets",
            Description = "Exporting more than ~10k rows spins and eventually fails. Smaller exports are fine.",
            Status = TicketStatus.Open, Priority = TicketPriority.Medium, CreatedByUserId = colleague.Id,
            CreatedAt = now.AddDays(-2), UpdatedAt = now.AddDays(-1).AddHours(-3),
        };
        exportTicket.Comments.Add(new TicketComment { AuthorUserId = consultant.Id, Body = "We'll move the export to a background job and stream the file so it isn't bound by the request timeout. Scoping it for the next sprint.", CreatedAt = now.AddDays(-1).AddHours(-3) });

        var entraTicket = new SupportTicket
        {
            Title = "Add sign-in with Microsoft Entra ID",
            Description = "Several of our staff would prefer to sign in with their work Microsoft accounts.",
            Status = TicketStatus.Resolved, Priority = TicketPriority.Low, CreatedByUserId = client.Id,
            CreatedAt = now.AddDays(-20), UpdatedAt = now.AddDays(-9),
        };
        entraTicket.Comments.Add(new TicketComment { AuthorUserId = consultant.Id, Body = "Shipped — Entra ID is now an option on the sign-in screen. Let us know how it lands with the team.", CreatedAt = now.AddDays(-9) });

        website.Tickets.Add(ssoTicket);
        website.Tickets.Add(exportTicket);
        website.Tickets.Add(entraTicket);

        db.Projects.AddRange(website, migration);
        await db.SaveChangesAsync();

        // --- Invoices ---
        var invoice1 = new Invoice
        {
            Number = "INV-0001", ProjectId = website.Id, ClientUserId = client.Id, Status = InvoiceStatus.Sent,
            IssueDate = new DateOnly(2026, 10, 1), DueDate = new DateOnly(2026, 10, 31),
            Notes = "Payable within 30 days by bank transfer.",
            Lines =
            {
                new InvoiceLineItem { Description = "Discovery & solution design", Quantity = 4, UnitPrice = 650 },
                new InvoiceLineItem { Description = "Sprint 1 — authentication & portal shell", Quantity = 1, UnitPrice = 6500 },
            },
        };
        var invoice2 = new Invoice
        {
            Number = "INV-0002", ProjectId = website.Id, ClientUserId = client.Id, Status = InvoiceStatus.Paid,
            IssueDate = new DateOnly(2026, 11, 1), DueDate = new DateOnly(2026, 11, 30),
            Notes = "Thank you for your business.",
            Lines =
            {
                new InvoiceLineItem { Description = "Sprint 2 — projects, documents & tickets", Quantity = 1, UnitPrice = 7200 },
                new InvoiceLineItem { Description = "Accessibility review", Quantity = 2, UnitPrice = 480 },
            },
        };
        db.Invoices.AddRange(invoice1, invoice2);

        // --- Notifications (client sees their own; consultant sees theirs) ---
        db.Notifications.AddRange(
            new Notification { RecipientUserId = client.Id, Message = $"New invoice {invoice1.Number}", LinkPath = $"/invoices/{invoice1.Id}", CreatedAt = now.AddDays(-1) },
            new Notification { RecipientUserId = client.Id, Message = $"New reply on '{ssoTicket.Title}'", LinkPath = $"/tickets/{ssoTicket.Id}", CreatedAt = now.AddHours(-6) },
            new Notification { RecipientUserId = client.Id, Message = $"Invoice {invoice2.Number} marked paid", LinkPath = $"/invoices/{invoice2.Id}", IsRead = true, CreatedAt = now.AddDays(-8) },
            new Notification { RecipientUserId = client.Id, Message = $"Ticket '{entraTicket.Title}' is now resolved", LinkPath = $"/tickets/{entraTicket.Id}", IsRead = true, CreatedAt = now.AddDays(-9) },
            new Notification { RecipientUserId = consultant.Id, Message = $"New ticket: '{exportTicket.Title}'", LinkPath = $"/tickets/{exportTicket.Id}", CreatedAt = now.AddDays(-2) },
            new Notification { RecipientUserId = consultant.Id, Message = $"New reply on '{ssoTicket.Title}'", LinkPath = $"/tickets/{ssoTicket.Id}", CreatedAt = now.AddDays(-4) });

        // --- Activity trail ---
        ActivityEvent Act(string actor, string action, string type, string summary, string owner, string link, DateTimeOffset at) =>
            new() { ActorUserId = actor, Action = action, EntityType = type, Summary = summary, ClientUserId = owner, LinkPath = link, CreatedAt = at };

        db.ActivityEvents.AddRange(
            Act(consultant.Id, "created", "Project", $"created project '{website.Name}'", client.Id, $"/projects/{website.Id}", now.AddDays(-30)),
            Act(client.Id, "created", "Ticket", $"raised ticket '{entraTicket.Title}'", client.Id, $"/tickets/{entraTicket.Id}", now.AddDays(-20)),
            Act(consultant.Id, "status changed", "Ticket", $"resolved ticket '{entraTicket.Title}'", client.Id, $"/tickets/{entraTicket.Id}", now.AddDays(-9)),
            Act(consultant.Id, "created", "Invoice", $"raised invoice {invoice1.Number}", client.Id, $"/invoices/{invoice1.Id}", now.AddDays(-14)),
            Act(consultant.Id, "created", "Project", $"created project '{migration.Name}'", client.Id, $"/projects/{migration.Id}", now.AddDays(-12)),
            Act(client.Id, "created", "Ticket", $"raised ticket '{ssoTicket.Title}'", client.Id, $"/tickets/{ssoTicket.Id}", now.AddDays(-5)),
            Act(consultant.Id, "status changed", "Invoice", $"marked invoice {invoice2.Number} paid", client.Id, $"/invoices/{invoice2.Id}", now.AddDays(-8)),
            Act(colleague.Id, "created", "Ticket", $"raised ticket '{exportTicket.Title}'", colleague.Id, $"/tickets/{exportTicket.Id}", now.AddDays(-2)),
            Act(consultant.Id, "commented", "Ticket", $"replied on ticket '{ssoTicket.Title}'", client.Id, $"/tickets/{ssoTicket.Id}", now.AddHours(-6)));

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string displayName,
        string? company,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
            return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName,
            CompanyName = company
        };

        await userManager.CreateAsync(user, DemoPassword);
        await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
