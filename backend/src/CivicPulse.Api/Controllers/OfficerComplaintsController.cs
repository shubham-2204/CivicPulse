using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-21 officer assigned-work list (TRD §9.7).</summary>
[ApiController]
[Route("api/v1/officer/complaints")]
[Authorize(Policy = AuthPolicies.Officer)]
public sealed class OfficerComplaintsController : ControllerBase
{
    private readonly ListAssignedComplaints _listAssigned;
    private readonly ICurrentUser _currentUser;

    public OfficerComplaintsController(
        ListAssignedComplaints listAssigned,
        ICurrentUser currentUser)
    {
        _listAssigned = listAssigned;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] string? q,
        [FromQuery] int page = 0,
        CancellationToken cancellationToken = default)
    {
        var result = await _listAssigned.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            new ComplaintFilter
            {
                Page = page,
                Status = status,
                Q = q,
            },
            cancellationToken);
        return Ok(result);
    }
}
