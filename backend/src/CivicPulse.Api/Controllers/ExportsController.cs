using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Insights;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-41 CSV export of the caller's scope (TRD §9.11).</summary>
[ApiController]
[Route("api/v1/exports")]
[Authorize(Policy = AuthPolicies.AnyUser)]
public sealed class ExportsController : ControllerBase
{
    private readonly ExportComplaintsCsv _export;
    private readonly ICurrentUser _currentUser;

    public ExportsController(ExportComplaintsCsv export, ICurrentUser currentUser)
    {
        _export = export;
        _currentUser = currentUser;
    }

    [HttpGet("complaints.csv")]
    public async Task<IActionResult> Complaints(
        [FromQuery] string? status,
        [FromQuery] string? q,
        [FromQuery] long? categoryId,
        CancellationToken cancellationToken)
    {
        var bytes = await _export.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            new ComplaintFilter { Status = status, Q = q, CategoryId = categoryId },
            cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return File(bytes, "text/csv; charset=utf-8", "civicpulse-reports.csv");
    }
}
