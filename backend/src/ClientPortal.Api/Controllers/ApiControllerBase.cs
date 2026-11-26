using System.Security.Claims;
using ClientPortal.Domain.Common;
using Microsoft.AspNetCore.Mvc;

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
}
