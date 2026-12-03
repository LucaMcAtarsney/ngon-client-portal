using ClientPortal.Application.Activity;
using ClientPortal.Application.Ai;
using ClientPortal.Application.Common.Interfaces;
using ClientPortal.Application.Notifications;
using ClientPortal.Application.Organizations;
using ClientPortal.Infrastructure.Organizations;
using ClientPortal.Application.Dashboard;
using ClientPortal.Application.Documents;
using ClientPortal.Application.Invoices;
using ClientPortal.Application.Projects;
using ClientPortal.Application.Tickets;
using ClientPortal.Application.Users;
using ClientPortal.Infrastructure.Activity;
using ClientPortal.Infrastructure.Ai;
using ClientPortal.Infrastructure.Notifications;
using ClientPortal.Infrastructure.Users;
using ClientPortal.Infrastructure.Invoices;
using ClientPortal.Infrastructure.Dashboard;
using ClientPortal.Infrastructure.Documents;
using ClientPortal.Infrastructure.Identity;
using ClientPortal.Infrastructure.Projects;
using ClientPortal.Infrastructure.Storage;
using ClientPortal.Infrastructure.Tickets;
using ClientPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClientPortal.Infrastructure;

/// <summary>
/// Composition root for the infrastructure layer. The API project calls this so
/// it never has to reference EF Core or storage concerns directly.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=clientportal.db";

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders(); // password-reset tokens

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddScoped<ITokenService, TokenService>();
        services.Configure<LocalFileStorageOptions>(configuration.GetSection(LocalFileStorageOptions.SectionName));
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<INotificationService, NotificationService>();

        // AI behind the IChatModel abstraction. Provider is config-selected:
        // "ollama" (local, default) or "openai" (any OpenAI-compatible host such
        // as Groq) — so the same build runs locally and in the cloud.
        var aiSection = configuration.GetSection(AiOptions.SectionName);
        services.Configure<AiOptions>(aiSection);
        var aiOptions = aiSection.Get<AiOptions>() ?? new AiOptions();

        if (aiOptions.IsOpenAi)
        {
            // OpenAI-compatible base URLs must end with a trailing slash so the
            // relative "chat/completions" resolves correctly.
            var baseUrl = aiOptions.Endpoint.EndsWith('/') ? aiOptions.Endpoint : aiOptions.Endpoint + "/";
            services.AddHttpClient<IChatModel, OpenAiChatModel>(client =>
            {
                client.BaseAddress = new Uri(baseUrl);
                client.Timeout = TimeSpan.FromMinutes(2);
            });
        }
        else
        {
            services.AddHttpClient<IChatModel, OllamaChatModel>(client =>
            {
                client.BaseAddress = new Uri(aiOptions.Endpoint);
                client.Timeout = TimeSpan.FromMinutes(2);
            });
        }

        services.AddScoped<IAiAssistant, AiAssistant>();

        return services;
    }
}
