using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-01 liveness probe (TRD 9.3). No database access.</summary>
[ApiController]
[Route("api/v1")]
public sealed class HealthController : ControllerBase
{
    [HttpGet("health")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Get()
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(new HealthResponse("UP"));
    }

    public sealed record HealthResponse(string Status);
}
