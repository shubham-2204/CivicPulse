using CivicPulse.Api.Contracts;
using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-19 and API-20 citizen complaint lists (TRD §9.7).</summary>
[ApiController]
[Route("api/v1/me/complaints")]
[Authorize(Policy = AuthPolicies.Citizen)]
public sealed class MeComplaintsController : ControllerBase
{
    private readonly ListMyComplaints _listMine;
    private readonly ListMyDeletedComplaints _listDeleted;
    private readonly ICurrentUser _currentUser;

    public MeComplaintsController(
        ListMyComplaints listMine,
        ListMyDeletedComplaints listDeleted,
        ICurrentUser currentUser)
    {
        _listMine = listMine;
        _listDeleted = listDeleted;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] string? q,
        [FromQuery] int page = 0,
        CancellationToken cancellationToken = default)
    {
        var result = await _listMine.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            new ComplaintFilter { Page = page, Status = status, Q = q },
            cancellationToken);
        return Ok(new MyComplaintsResponse(result.Page, result.Counts));
    }

    [HttpGet("deleted")]
    public async Task<IActionResult> ListDeleted(
        [FromQuery] int page = 0,
        CancellationToken cancellationToken = default)
    {
        var result = await _listDeleted.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            page,
            cancellationToken);
        return Ok(result);
    }
}
