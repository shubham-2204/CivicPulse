using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-22 administrator all-complaints queue (TRD §9.7).</summary>
[ApiController]
[Route("api/v1/admin/complaints")]
[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class AdminComplaintsController : ControllerBase
{
    private readonly ListAllComplaints _listAll;
    private readonly ICurrentUser _currentUser;

    public AdminComplaintsController(ListAllComplaints listAll, ICurrentUser currentUser)
    {
        _listAll = listAll;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] string? q,
        [FromQuery] long? categoryId,
        [FromQuery] int page = 0,
        CancellationToken cancellationToken = default)
    {
        var result = await _listAll.ExecuteAsync(
            _currentUser.Role,
            new ComplaintFilter
            {
                Page = page,
                Status = status,
                Q = q,
                CategoryId = categoryId,
            },
            cancellationToken);
        return Ok(result);
    }
}
