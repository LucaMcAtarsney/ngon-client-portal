using ClientPortal.Application.Activity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize]
public class ActivityController : ApiControllerBase
{
    private readonly IActivityService _activity;

    public ActivityController(IActivityService activity) => _activity = activity;

    /// <summary>Recent audit events, scoped by role (consultants see everything).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ActivityDto>>> GetRecent([FromQuery] int limit = 50) =>
        Ok(await _activity.GetRecentAsync(CurrentUserId, IsConsultant, limit));
}
