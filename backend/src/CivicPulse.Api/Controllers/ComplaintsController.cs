using CivicPulse.Api.Contracts;
using CivicPulse.Api.Mapping;
using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace CivicPulse.Api.Controllers;

/// <summary>Complaint submit, similar, detail, evidence, and citizen actions (TRD §9.6–§9.9).</summary>
[ApiController]
[Route("api/v1/complaints")]
public sealed class ComplaintsController : ControllerBase
{
    private const long PhotoEndpointBodyLimitBytes = 6L * 1024 * 1024;
    private const int PhotoEndpointTimeoutMilliseconds = 30_000;

    private readonly FindSimilarComplaints _findSimilar;
    private readonly SubmitComplaint _submit;
    private readonly RefuseComplaintEdit _refuseEdit;
    private readonly GetComplaintDetail _getDetail;
    private readonly GetEvidenceContent _getEvidence;
    private readonly ConfirmComplaint _confirm;
    private readonly ReopenComplaint _reopen;
    private readonly SoftDeleteComplaint _softDelete;
    private readonly RestoreComplaint _restore;
    private readonly ICurrentUser _currentUser;

    public ComplaintsController(
        FindSimilarComplaints findSimilar,
        SubmitComplaint submit,
        RefuseComplaintEdit refuseEdit,
        GetComplaintDetail getDetail,
        GetEvidenceContent getEvidence,
        ConfirmComplaint confirm,
        ReopenComplaint reopen,
        SoftDeleteComplaint softDelete,
        RestoreComplaint restore,
        ICurrentUser currentUser)
    {
        _findSimilar = findSimilar;
        _submit = submit;
        _refuseEdit = refuseEdit;
        _getDetail = getDetail;
        _getEvidence = getEvidence;
        _confirm = confirm;
        _reopen = reopen;
        _softDelete = softDelete;
        _restore = restore;
        _currentUser = currentUser;
    }

    [HttpGet("similar")]
    [Authorize(Policy = AuthPolicies.Citizen)]
    public async Task<IActionResult> Similar(
        [FromQuery] long? categoryId,
        [FromQuery] double? lat,
        [FromQuery] double? lon,
        CancellationToken cancellationToken)
    {
        var result = await _findSimilar.ExecuteAsync(categoryId, lat, lon, cancellationToken);
        return Ok(new SimilarComplaintsResponse(result.Items));
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = AuthPolicies.AnyUser)]
    public async Task<IActionResult> Detail(long id, CancellationToken cancellationToken)
    {
        var result = await _getDetail.ExecuteAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            cancellationToken);
        return Ok(ComplaintDetailMapper.ToView(result));
    }

    [HttpGet("{id:long}/evidence/{evidenceId:long}")]
    [Authorize(Policy = AuthPolicies.AnyUser)]
    public async Task<IActionResult> Evidence(
        long id,
        long evidenceId,
        CancellationToken cancellationToken)
    {
        var result = await _getEvidence.ExecuteAsync(
            id,
            evidenceId,
            _currentUser.Id,
            _currentUser.Role,
            cancellationToken);

        Response.Headers.CacheControl = "no-store, private";
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers[HeaderNames.ContentDisposition] = "inline";
        return File(result.Bytes, result.ContentType);
    }

    [HttpPost]
    [Authorize(Policy = AuthPolicies.Citizen)]
    [RequestSizeLimit(PhotoEndpointBodyLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = PhotoEndpointBodyLimitBytes, ValueCountLimit = 12)]
    [RequestTimeout(PhotoEndpointTimeoutMilliseconds)]
    public async Task<IActionResult> Submit(
        [FromForm] SubmitComplaintForm? form,
        CancellationToken cancellationToken)
    {
        if (form is null && !ModelState.IsValid)
        {
            throw new ValidationException(ErrorCodes.MalformedRequest);
        }

        form ??= new SubmitComplaintForm();

        byte[]? photoBytes = null;
        if (form.Photo is { Length: > 0 })
        {
            await using var stream = form.Photo.OpenReadStream();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory, cancellationToken);
            photoBytes = memory.ToArray();
        }

        var result = await _submit.ExecuteAsync(
            _currentUser.Id,
            _currentUser.Role,
            new SubmitComplaintCommand
            {
                CategoryId = form.CategoryId,
                Title = form.Title,
                Description = form.Description,
                Address = form.Address,
                Latitude = form.Latitude,
                Longitude = form.Longitude,
                Anonymous = form.Anonymous ?? false,
                LinkedComplaintId = form.LinkedComplaintId,
                PhotoBytes = photoBytes,
            },
            cancellationToken);

        Response.Headers.Location = $"/api/v1/complaints/{result.Id}";
        return StatusCode(StatusCodes.Status201Created, new SubmitComplaintResponse(
            result.Id,
            result.Reference,
            result.Status,
            result.Department,
            result.DueAt));
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = AuthPolicies.Citizen)]
    public async Task<IActionResult> Edit(long id, CancellationToken cancellationToken)
    {
        Response.Headers.Append("Allow", "GET");
        await _refuseEdit.ExecuteAsync(id, _currentUser.Id, _currentUser.Role, cancellationToken);
        return new EmptyResult();
    }

    [HttpPost("{id:long}/confirm")]
    [Authorize(Policy = AuthPolicies.Citizen)]
    public async Task<IActionResult> Confirm(long id, CancellationToken cancellationToken)
    {
        var result = await _confirm.ExecuteAsync(id, _currentUser.Id, _currentUser.Role, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:long}/reopen")]
    [Authorize(Policy = AuthPolicies.Citizen)]
    public async Task<IActionResult> Reopen(
        long id,
        [FromBody] ComplaintNoteRequest? body,
        CancellationToken cancellationToken)
    {
        var result = await _reopen.ExecuteAsync(
            id,
            _currentUser.Id,
            _currentUser.Role,
            body?.Note,
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:long}/delete")]
    [Authorize(Policy = AuthPolicies.Citizen)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var result = await _softDelete.ExecuteAsync(id, _currentUser.Id, _currentUser.Role, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:long}/restore")]
    [Authorize(Policy = AuthPolicies.Citizen)]
    public async Task<IActionResult> Restore(long id, CancellationToken cancellationToken)
    {
        var result = await _restore.ExecuteAsync(id, _currentUser.Id, _currentUser.Role, cancellationToken);
        return Ok(result);
    }
}
