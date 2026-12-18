using CivicPulse.Api.Security;
using CivicPulse.Application.Administration;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-40 officer dashboard (TRD §9.11).</summary>
[ApiController]
[Route("api/v1/officer/dashboard")]
[Authorize(Policy = AuthPolicies.Officer)]
public sealed class OfficerDashboardController : ControllerBase
{
    private readonly GetOfficerDashboard _dashboard;
    private readonly ICurrentUser _currentUser;

    public OfficerDashboardController(GetOfficerDashboard dashboard, ICurrentUser currentUser)
    {
        _dashboard = dashboard;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _dashboard.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            cancellationToken);
        return Ok(result);
    }
}
