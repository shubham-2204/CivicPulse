using CivicPulse.Api.Security;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Api.Controllers;

/// <summary>API-16 similar, API-17 submit, API-18 edit refusal (TRD §9.6).</summary>
[ApiController]
[Route("api/v1/complaints")]
public sealed class ComplaintsController : ControllerBase
{
    private const long PhotoEndpointBodyLimitBytes = 6L * 1024 * 1024;

    private readonly FindSimilarComplaints _findSimilar;
    private readonly SubmitComplaint _submit;
    private readonly RefuseComplaintEdit _refuseEdit;
    private readonly ICurrentUser _currentUser;
    private readonly IApplicationDbContext _db;

    public ComplaintsController(
        FindSimilarComplaints findSimilar,
        SubmitComplaint submit,
        RefuseComplaintEdit refuseEdit,
        ICurrentUser currentUser,
        IApplicationDbContext db)
    {
        _findSimilar = findSimilar;
        _submit = submit;
        _refuseEdit = refuseEdit;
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

    [HttpPost]
    [Authorize(Policy = AuthPolicies.Citizen)]
    [RequestSizeLimit(PhotoEndpointBodyLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = PhotoEndpointBodyLimitBytes)]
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

    public sealed record SimilarResponse(IReadOnlyList<SimilarComplaintItem> Items);

    public sealed record SubmitResponse(
        long Id,
        string Reference,
        string Status,
        SubmitDepartment Department,
        DateTime DueAt);
}
