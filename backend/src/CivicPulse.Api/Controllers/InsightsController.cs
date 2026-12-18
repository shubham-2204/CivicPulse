using CivicPulse.Api.Security;
using CivicPulse.Application.Insights;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-38 role-scoped insights (TRD §9.11).</summary>
[ApiController]
[Route("api/v1/insights")]
[Authorize(Policy = AuthPolicies.AnyUser)]
public sealed class InsightsController : ControllerBase
{
    private readonly GetInsights _insights;
    private readonly ICurrentUser _currentUser;

    public InsightsController(GetInsights insights, ICurrentUser currentUser)
    {
        _insights = insights;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _insights.ExecuteAsync(
            _currentUser.Id, _currentUser.Role, cancellationToken);
        return Ok(result);
    }
}
