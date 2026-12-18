using CivicPulse.Api.Security;
using CivicPulse.Application.Administration;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-39 administrator dashboard (TRD §9.11).</summary>
[ApiController]
[Route("api/v1/admin/dashboard")]
[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class AdminDashboardController : ControllerBase
{
    private readonly GetAdminDashboard _dashboard;
    private readonly ICurrentUser _currentUser;

    public AdminDashboardController(GetAdminDashboard dashboard, ICurrentUser currentUser)
    {
        _dashboard = dashboard;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _dashboard.ExecuteAsync(_currentUser.Role, cancellationToken);
        return Ok(result);
    }
}
