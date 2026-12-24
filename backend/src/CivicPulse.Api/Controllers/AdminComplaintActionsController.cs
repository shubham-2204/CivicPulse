using CivicPulse.Api.Contracts;
using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>Administrator assign and reject actions on a complaint (TRD §9.9).</summary>
[ApiController]
[Route("api/v1/complaints")]
public sealed class AdminComplaintActionsController : ControllerBase
{
    private readonly AssignComplaint _assign;
    private readonly RejectComplaint _reject;
    private readonly ICurrentUser _currentUser;

    public AdminComplaintActionsController(
        AssignComplaint assign,
        RejectComplaint reject,
        ICurrentUser currentUser)
    {
        _assign = assign;
        _reject = reject;
        _currentUser = currentUser;
    }

    [HttpPost("{id:long}/assign")]
    [Authorize(Policy = AuthPolicies.Administrator)]
    public async Task<IActionResult> Assign(
        long id,
        [FromBody] AssignComplaintRequest? body,
        CancellationToken cancellationToken)
    {
        var result = await _assign.ExecuteAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            body?.DepartmentId,
            body?.OfficerId,
            body?.Note,
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:long}/reject")]
    [Authorize(Policy = AuthPolicies.Administrator)]
    public async Task<IActionResult> Reject(
        long id,
        [FromBody] ComplaintNoteRequest? body,
        CancellationToken cancellationToken)
    {
        var result = await _reject.ExecuteAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            body?.Note,
            cancellationToken);
        return Ok(result);
    }
}
