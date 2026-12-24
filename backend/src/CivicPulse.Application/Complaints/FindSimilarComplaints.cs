using CivicPulse.Application.Persistence;
using CivicPulse.Application.Validation;
using CivicPulse.Domain;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Geography;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-16 duplicate suggestions within 250 m (TRD §9.6, §18.2).</summary>
public sealed class FindSimilarComplaints
{
    private static readonly ComplaintStatus[] _eligibleStatuses =
    [
        ComplaintStatus.Reported,
        ComplaintStatus.Assigned,
        ComplaintStatus.InProgress,
        ComplaintStatus.Resolved,
    ];

    private readonly IApplicationDbContext _db;

    public FindSimilarComplaints(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<SimilarComplaintsResult> ExecuteAsync(
        long? categoryId,
        double? latitude,
        double? longitude,
        CancellationToken cancellationToken = default)
    {
        if (categoryId is null or <= 0)
        {
            throw new ValidationException(ErrorCodes.CategoryInvalid);
        }

        if (!CoordinateRules.IsValid(latitude, longitude))
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]>
                {
                    ["lat"] = ["INVALID_COORDINATE"],
                    ["lon"] = ["INVALID_COORDINATE"],
                });
        }

        var categoryExists = await _db.Categories.AsNoTracking()
            .AnyAsync(c => c.Id == categoryId.Value, cancellationToken);
        if (!categoryExists)
        {
            throw new ValidationException(ErrorCodes.CategoryInvalid);
        }

        var lat = latitude!.Value;
        var lon = longitude!.Value;
        var box = GeoDistance.BoundingBox(lat, lon, DomainLimits.DuplicateSuggestionRadiusMeters);

        var nearby = _db.Complaints.AsNoTracking()
            .Where(c => c.DeletedAt == null)
            .Where(c => c.CategoryId == categoryId.Value)
            .Where(c => _eligibleStatuses.Contains(c.Status))
            .Where(c => c.Latitude >= box.MinLatitude && c.Latitude <= box.MaxLatitude);
        nearby = FilterLongitude(nearby, box);

        var candidates = await nearby
            .Select(c => new SimilarCandidateRow(
                c.Id,
                c.Reference,
                c.Title,
                c.Address,
                c.Status,
                c.Latitude,
                c.Longitude,
                c.IssueRootId))
            .ToListAsync(cancellationToken);

        var inBox = candidates.Where(c => box.Contains(c.Latitude, c.Longitude)).ToList();
        var ids = inBox.Select(c => c.Id).ToArray();
        var supportCounts = await _db.ComplaintSupports.AsNoTracking()
            .Where(s => ids.Contains(s.ComplaintId))
            .GroupBy(s => s.ComplaintId)
            .Select(g => new { ComplaintId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ComplaintId, x => x.Count, cancellationToken);

        var roots = inBox.Select(c => c.IssueRootId ?? c.Id).Distinct().ToArray();
        var reporterCounts = await IssueReporterCounts.ForRootsAsync(_db, roots, cancellationToken);

        var items = new List<SimilarComplaintItem>();
        foreach (var complaint in inBox)
        {
            var metres = GeoDistance.MetresBetween(lat, lon, complaint.Latitude, complaint.Longitude);
            if (metres > DomainLimits.DuplicateSuggestionRadiusMeters)
            {
                continue;
            }

            supportCounts.TryGetValue(complaint.Id, out var supporters);
            var root = complaint.IssueRootId ?? complaint.Id;
            var reporterCount = reporterCounts.GetValueOrDefault(root);
            if (reporterCount < 1)
            {
                reporterCount = 1;
            }

            items.Add(new SimilarComplaintItem(
                complaint.Id,
                complaint.Reference,
                complaint.Title,
                complaint.Address,
                ComplaintStatusLiteral.ToLiteral(complaint.Status),
                metres,
                supporters,
                PriorityLiteral.ToLiteral(PriorityCalculator.For(reporterCount, complaint.Status)),
                metres <= DomainLimits.DuplicateLinkRadiusMeters));
        }

        var ordered = items
            .OrderBy(i => i.DistanceMeters)
            .ThenBy(i => i.Id)
            .Take(5)
            .ToArray();

        return new SimilarComplaintsResult(ordered);
    }

    private static IQueryable<Complaint> FilterLongitude(
        IQueryable<Complaint> query,
        GeoBoundingBox box)
    {
        if (box.LongitudeRanges.Count == 1)
        {
            var (minLon, maxLon) = box.LongitudeRanges[0];
            if (minLon <= -180.0 && maxLon >= 180.0)
            {
                return query;
            }

            return query.Where(c => c.Longitude >= minLon && c.Longitude <= maxLon);
        }

        var west = box.LongitudeRanges[0];
        var east = box.LongitudeRanges[1];
        return query.Where(c =>
            (c.Longitude >= west.MinLon && c.Longitude <= west.MaxLon)
            || (c.Longitude >= east.MinLon && c.Longitude <= east.MaxLon));
    }

    private sealed record SimilarCandidateRow(
        long Id,
        string Reference,
        string Title,
        string Address,
        ComplaintStatus Status,
        double Latitude,
        double Longitude,
        long? IssueRootId);
}

public sealed record SimilarComplaintsResult(IReadOnlyList<SimilarComplaintItem> Items);

public sealed record SimilarComplaintItem(
    long Id,
    string Reference,
    string Title,
    string Address,
    string Status,
    double DistanceMeters,
    int SupporterCount,
    string Priority,
    bool CanLink);
