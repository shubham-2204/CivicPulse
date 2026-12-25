using CivicPulse.Application.Insights;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>Public statistics and tracking.</summary>
[ApiController]
[Route("api/v1/public")]
public sealed class PublicController : ControllerBase
{
    private readonly GetPublicStatistics _statistics;
    private readonly GetPublicTracking _tracking;

    public PublicController(GetPublicStatistics statistics, GetPublicTracking tracking)
    {
        _statistics = statistics;
        _tracking = tracking;
    }

    [HttpGet("statistics")]
    [AllowAnonymous]
    public async Task<IActionResult> Statistics(CancellationToken cancellationToken)
    {
        var result = await _statistics.ExecuteAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("tracking/{reference}")]
    [AllowAnonymous]
    public async Task<IActionResult> Tracking(string reference, CancellationToken cancellationToken)
    {
        var result = await _tracking.ExecuteAsync(reference, cancellationToken);
        return Ok(result);
    }
}
