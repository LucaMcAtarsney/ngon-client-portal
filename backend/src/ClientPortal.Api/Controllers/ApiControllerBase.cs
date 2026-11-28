using System.Security.Claims;
using ClientPortal.Application.Activity;
using ClientPortal.Application.Notifications;
using ClientPortal.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace ClientPortal.Api.Controllers;

/// <summary>Shared base exposing the acting user's identity from JWT claims.</summary>
[ApiController]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Authenticated request is missing a user id claim.");

    protected bool IsConsultant => User.IsInRole(Roles.Consultant);

    /// <summary>
    /// Appends an audit event for the acting user. Resolved per-call to keep
    /// controller constructors unchanged; recording is best-effort and never
    /// surfaces an error to the caller.
    /// </summary>
    protected Task RecordActivityAsync(RecordActivity activity) =>
        HttpContext.RequestServices.GetRequiredService<IActivityService>()
            .RecordAsync(CurrentUserId, activity);

    /// <summary>Per-user notifications, resolved per-call like the activity recorder.</summary>
    protected INotificationService Notifications =>
        HttpContext.RequestServices.GetRequiredService<INotificationService>();
}
