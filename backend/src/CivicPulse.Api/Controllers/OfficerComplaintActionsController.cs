using CivicPulse.Api.Contracts;
using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>Officer start, progress, and resolve actions on a complaint (TRD §9.9).</summary>
[ApiController]
[Route("api/v1/complaints")]
public sealed class OfficerComplaintActionsController : ControllerBase
{
    private const long PhotoEndpointBodyLimitBytes = 6L * 1024 * 1024;
    private const int PhotoEndpointTimeoutMilliseconds = 30_000;

    private readonly StartWorkComplaint _startWork;
    private readonly PostProgressComplaint _postProgress;
    private readonly ResolveComplaint _resolve;
    private readonly ICurrentUser _currentUser;

    public OfficerComplaintActionsController(
        StartWorkComplaint startWork,
        PostProgressComplaint postProgress,
        ResolveComplaint resolve,
        ICurrentUser currentUser)
    {
        _startWork = startWork;
        _postProgress = postProgress;
        _resolve = resolve;
        _currentUser = currentUser;
    }

    [HttpPost("{id:long}/start")]
    [Authorize(Policy = AuthPolicies.Officer)]
    public async Task<IActionResult> Start(
        long id,
        [FromBody] ComplaintNoteRequest? body,
        CancellationToken cancellationToken)
    {
        var result = await _startWork.ExecuteAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            body?.Note,
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:long}/progress")]
    [Authorize(Policy = AuthPolicies.Officer)]
    public async Task<IActionResult> Progress(
        long id,
        [FromBody] ComplaintNoteRequest? body,
        CancellationToken cancellationToken)
    {
        var result = await _postProgress.ExecuteAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            body?.Note,
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:long}/resolve")]
    [Authorize(Policy = AuthPolicies.Officer)]
    [RequestSizeLimit(PhotoEndpointBodyLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = PhotoEndpointBodyLimitBytes, ValueCountLimit = 12)]
    [RequestTimeout(PhotoEndpointTimeoutMilliseconds)]
    public async Task<IActionResult> Resolve(
        long id,
        [FromForm] ResolveComplaintForm? form,
        CancellationToken cancellationToken)
    {
        if (form is null && !ModelState.IsValid)
        {
            throw new ValidationException(ErrorCodes.MalformedRequest);
        }

        form ??= new ResolveComplaintForm();

        byte[] photoBytes = [];
        if (form.Photo is { Length: > 0 })
        {
            await using var stream = form.Photo.OpenReadStream();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory, cancellationToken);
            photoBytes = memory.ToArray();
        }

        var result = await _resolve.ExecuteAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            form.Note,
            photoBytes,
            cancellationToken);
        return Ok(result);
    }
}
