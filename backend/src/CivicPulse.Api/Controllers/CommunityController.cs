using CivicPulse.Api.Security;
using CivicPulse.Application.Community;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-37 community support (TRD §9.10).</summary>
[ApiController]
[Route("api/v1/community")]
public sealed class CommunityController : ControllerBase
{
    private readonly SupportComplaint _support;
    private readonly ICurrentUser _currentUser;

    public CommunityController(SupportComplaint support, ICurrentUser currentUser)
    {
        _support = support;
        _currentUser = currentUser;
    }

    [HttpPost("issues/{id:long}/support")]
    [Authorize(Policy = AuthPolicies.Citizen)]
    public async Task<IActionResult> Support(long id, CancellationToken cancellationToken)
    {
        var result = await _support.ExecuteAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            cancellationToken);
        return Ok(new { supported = result.Supported, supporterCount = result.SupporterCount });
    }
}
