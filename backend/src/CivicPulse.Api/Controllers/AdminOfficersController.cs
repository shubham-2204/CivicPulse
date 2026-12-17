using CivicPulse.Api.Security;
using CivicPulse.Application.Administration;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-42 to API-45 officer management (TRD §9.12).</summary>
[ApiController]
[Route("api/v1/admin/officers")]
[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class AdminOfficersController : ControllerBase
{
    private readonly ListOfficers _list;
    private readonly CreateOfficer _create;
    private readonly SetOfficerEnabled _setEnabled;
    private readonly ICurrentUser _currentUser;

    public AdminOfficersController(
        ListOfficers list,
        CreateOfficer create,
        SetOfficerEnabled setEnabled,
        ICurrentUser currentUser)
    {
        _list = list;
        _create = create;
        _setEnabled = setEnabled;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] long? departmentId,
        [FromQuery] bool? enabled,
        CancellationToken cancellationToken = default)
    {
        var result = await _list.ExecuteAsync(
            _currentUser.Role,
            departmentId,
            enabled,
            cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateOfficerBody? body,
        CancellationToken cancellationToken = default)
    {
        var result = await _create.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            body?.DisplayName,
            body?.Email,
            body?.Password,
            body?.DepartmentId,
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("{id:long}/enable")]
    public async Task<IActionResult> Enable(long id, CancellationToken cancellationToken)
    {
        var result = await _setEnabled.EnableAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:long}/disable")]
    public async Task<IActionResult> Disable(long id, CancellationToken cancellationToken)
    {
        var result = await _setEnabled.DisableAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            cancellationToken);
        return Ok(result);
    }

    public sealed class CreateOfficerBody
    {
        public string? DisplayName { get; set; }

        public string? Email { get; set; }

        public string? Password { get; set; }

        public long? DepartmentId { get; set; }
    }
}
