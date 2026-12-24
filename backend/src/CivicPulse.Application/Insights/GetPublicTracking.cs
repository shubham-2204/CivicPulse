using CivicPulse.Application.Complaints;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Insights;

/// <summary>API-10 public tracking by reference (TRD §9.4, §18.1).</summary>
public sealed class GetPublicTracking
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public GetPublicTracking(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<PublicTrackingResult> ExecuteAsync(
        string? reference,
        CancellationToken cancellationToken = default)
    {
        if (!ReferenceNumber.TryNormalizeForLookup(reference, out var normalized))
        {
            throw new NotFoundException(ErrorCodes.TrackingNotFound);
        }

        var complaint = await _db.Complaints.AsNoTracking()
            .SingleOrDefaultAsync(
                c => c.Reference == normalized && c.DeletedAt == null,
                cancellationToken);
        if (complaint is null)
        {
            throw new NotFoundException(ErrorCodes.TrackingNotFound);
        }

        var category = await _db.Categories.AsNoTracking()
            .SingleAsync(c => c.Id == complaint.CategoryId, cancellationToken);
        var department = await _db.Departments.AsNoTracking()
            .SingleAsync(d => d.Id == complaint.DepartmentId, cancellationToken);
        var timeline = await PublicTimeline.LoadAsync(_db, complaint.Id, cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        return new PublicTrackingResult(
            complaint.Reference,
            complaint.Title,
            new PublicNamedItem(category.Name),
            new PublicNamedItem(department.Name),
            ComplaintStatusLiteral.ToLiteral(complaint.Status),
            complaint.ZoneCode,
            complaint.Address,
            complaint.CreatedAt,
            complaint.DueAt,
            SlaCalculator.IsOverdue(complaint.Status, complaint.DueAt, now),
            complaint.UpdatedAt,
            timeline);
    }
}
