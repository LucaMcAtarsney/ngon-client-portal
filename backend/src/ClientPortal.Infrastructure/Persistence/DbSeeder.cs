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

        website.Documents.Add(new Document
        {
            FileName = "statement-of-work.pdf",
            ContentType = "application/pdf",
            SizeBytes = 184_320,
            StorageKey = "seed/statement-of-work.pdf",
            UploadedByUserId = consultant.Id
        });

        var ticket = new SupportTicket
        {
            Title = "SSO login returns 500 on first attempt",
            Description = "Occasionally the first login after deployment fails, second succeeds.",
            Status = TicketStatus.InProgress,
            Priority = TicketPriority.High,
            CreatedByUserId = client.Id
        };
        ticket.Comments.Add(new TicketComment
        {
            AuthorUserId = consultant.Id,
            Body = "Thanks for flagging — looks like a cold-start on the token cache. Investigating."
        });
        website.Tickets.Add(ticket);

        db.Projects.AddRange(website, migration);
        await db.SaveChangesAsync();

        var invoice = new Invoice
        {
            Number = "INV-0001",
            ProjectId = website.Id,
            ClientUserId = client.Id,
            Status = InvoiceStatus.Sent,
            IssueDate = new DateOnly(2026, 10, 1),
            DueDate = new DateOnly(2026, 10, 31),
            Notes = "Payable within 30 days by bank transfer.",
            Lines =
            {
                new InvoiceLineItem { Description = "Discovery & solution design", Quantity = 4, UnitPrice = 650 },
                new InvoiceLineItem { Description = "Sprint 1 — authentication & portal shell", Quantity = 1, UnitPrice = 6500 },
            },
        };
        db.Invoices.Add(invoice);

        db.Notifications.Add(new Notification
        {
            RecipientUserId = client.Id,
            Message = $"New invoice {invoice.Number}",
            LinkPath = $"/invoices/{invoice.Id}",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-1),
        });

        db.ActivityEvents.AddRange(
            new ActivityEvent
            {
                ActorUserId = consultant.Id, Action = "created", EntityType = "Project",
                Summary = $"created project '{website.Name}'", ClientUserId = client.Id,
                LinkPath = $"/projects/{website.Id}", CreatedAt = DateTimeOffset.UtcNow.AddDays(-6),
            },
            new ActivityEvent
            {
                ActorUserId = client.Id, Action = "created", EntityType = "Ticket",
                Summary = $"raised ticket '{ticket.Title}'", ClientUserId = client.Id,
                LinkPath = $"/tickets/{ticket.Id}", CreatedAt = DateTimeOffset.UtcNow.AddDays(-2),
            },
            new ActivityEvent
            {
                ActorUserId = consultant.Id, Action = "created", EntityType = "Invoice",
                Summary = $"raised invoice {invoice.Number}", ClientUserId = client.Id,
                LinkPath = $"/invoices/{invoice.Id}", CreatedAt = DateTimeOffset.UtcNow.AddDays(-1),
            });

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
