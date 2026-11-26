using ClientPortal.Application.Users;
using ClientPortal.Domain.Common;
using ClientPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize(Roles = Roles.Consultant)]
public class UsersController : ApiControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    /// <summary>Lists client accounts so consultants can assign engagements.</summary>
    [HttpGet("clients")]
    public async Task<ActionResult<IReadOnlyList<ClientSummaryDto>>> GetClients()
    {
        var clients = await _userManager.GetUsersInRoleAsync(Roles.Client);
        var result = clients
            .OrderBy(u => u.DisplayName)
            .Select(u => new ClientSummaryDto(u.Id, u.DisplayName, u.CompanyName, u.Email!))
            .ToList();

        return Ok(result);
    }
}
