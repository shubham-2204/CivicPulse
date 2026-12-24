using CivicPulse.Api.Contracts;
using CivicPulse.Api.Security;
using CivicPulse.Application.Community;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-34 to API-37 community reads and support (TRD §9.10).</summary>
[ApiController]
[Route("api/v1/community")]
public sealed class CommunityController : ControllerBase
{
    private readonly GetCommunityMap _map;
    private readonly GetNearbyFeed _feed;
    private readonly GetCommunityIssueSummary _summary;
    private readonly SupportComplaint _support;
    private readonly ICurrentUser _currentUser;

    public CommunityController(
        GetCommunityMap map,
        GetNearbyFeed feed,
        GetCommunityIssueSummary summary,
        SupportComplaint support,
        ICurrentUser currentUser)
    {
        _map = map;
        _feed = feed;
        _summary = summary;
        _support = support;
        _currentUser = currentUser;
    }

    [HttpGet("map")]
    [Authorize(Policy = AuthPolicies.AnyUser)]
    public async Task<IActionResult> Map(
        [FromQuery] string? lat,
        [FromQuery] string? lon,
        [FromQuery] string? radiusKm,
        CancellationToken cancellationToken)
    {
        var result = await _map.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            lat,
            lon,
            radiusKm,
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("feed")]
    [Authorize(Policy = AuthPolicies.AnyUser)]
    public async Task<IActionResult> Feed(
        [FromQuery] string? lat,
        [FromQuery] string? lon,
        [FromQuery] string? radiusKm,
        CancellationToken cancellationToken)
    {
        var result = await _feed.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            lat,
            lon,
            radiusKm,
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("issues/{id:long}")]
    [Authorize(Policy = AuthPolicies.AnyUser)]
    public async Task<IActionResult> Issue(long id, CancellationToken cancellationToken)
    {
        var result = await _summary.ExecuteAsync(
            id, _currentUser.Id, _currentUser.Role, cancellationToken);
        return Ok(result);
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
        return Ok(new CommunitySupportResponse(result.Supported, result.SupporterCount));
    }
}
