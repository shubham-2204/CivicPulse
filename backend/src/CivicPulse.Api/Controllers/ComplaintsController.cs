using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
    private readonly AssignComplaint _assign;
    private readonly RejectComplaint _reject;
    private readonly StartWorkComplaint _startWork;
    private readonly PostProgressComplaint _postProgress;
    private readonly ResolveComplaint _resolve;
    private readonly ICurrentUser _currentUser;
    private readonly IApplicationDbContext _db;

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
        AssignComplaint assign,
        RejectComplaint reject,
        StartWorkComplaint startWork,
        PostProgressComplaint postProgress,
        ResolveComplaint resolve,
        ICurrentUser currentUser,
        IApplicationDbContext db)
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
        _assign = assign;
        _reject = reject;
        _startWork = startWork;
        _postProgress = postProgress;
        _resolve = resolve;
        _currentUser = currentUser;
        _db = db;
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
        return Ok(new SimilarResponse(result.Items));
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
        return Ok(result);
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
        [FromForm] SubmitComplaintForm form,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);

        byte[]? photoBytes = null;
        if (form.Photo is { Length: > 0 })
        {
            await using var stream = form.Photo.OpenReadStream();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory, cancellationToken);
            photoBytes = memory.ToArray();
        }

        var caller = await _db.Users.SingleAsync(u => u.Id == _currentUser.Id, cancellationToken);
        var result = await _submit.ExecuteAsync(
            caller,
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
        return StatusCode(StatusCodes.Status201Created, new SubmitResponse(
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
        [FromBody] NoteBody? body,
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

    [HttpPost("{id:long}/assign")]
    [Authorize(Policy = AuthPolicies.Administrator)]
    public async Task<IActionResult> Assign(
        long id,
        [FromBody] AssignBody? body,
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
        [FromBody] NoteBody? body,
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

    [HttpPost("{id:long}/start")]
    [Authorize(Policy = AuthPolicies.Officer)]
    public async Task<IActionResult> Start(
        long id,
        [FromBody] NoteBody? body,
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
        [FromBody] NoteBody? body,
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
        [FromForm] ResolveComplaintForm form,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);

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

    public sealed class AssignBody
    {
        public long? DepartmentId { get; set; }

        public long? OfficerId { get; set; }

        public string? Note { get; set; }
    }

    public sealed class SubmitComplaintForm
    {
        public long? CategoryId { get; set; }

        public string? Title { get; set; }

        public string? Description { get; set; }

        public string? Address { get; set; }

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }

        public bool? Anonymous { get; set; }

        public long? LinkedComplaintId { get; set; }

        public IFormFile? Photo { get; set; }
    }

    public sealed class NoteBody
    {
        public string? Note { get; set; }
    }

    public sealed class ResolveComplaintForm
    {
        public string? Note { get; set; }

        public IFormFile? Photo { get; set; }
    }

    public sealed record SimilarResponse(IReadOnlyList<SimilarComplaintItem> Items);

    public sealed record SubmitResponse(
        long Id,
        string Reference,
        string Status,
        SubmitDepartment Department,
        DateTime DueAt);
}
