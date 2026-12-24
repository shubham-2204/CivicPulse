using CivicPulse.Application.Administration;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Insights;

/// <summary>API-09 city-wide public statistics (TRD §9.4, §17.4).</summary>
public sealed class GetPublicStatistics
{
    private readonly IApplicationDbContext _db;
    private readonly IClosedComplaintAggregates _closedAggregates;
    private readonly IGazetteer _gazetteer;

    public GetPublicStatistics(
        IApplicationDbContext db,
        IClosedComplaintAggregates closedAggregates,
        IGazetteer gazetteer)
    {
        _db = db;
        _closedAggregates = closedAggregates;
        _gazetteer = gazetteer;
    }

    public async Task<PublicStatisticsResult> ExecuteAsync(
        CancellationToken cancellationToken = default)
    {
        var active = ComplaintScope.AllActive(_db.Complaints.AsNoTracking())
            .Where(c => c.Status != ComplaintStatus.Rejected);

        var awaitingReview = await active.CountAsync(
            c => c.Status == ComplaintStatus.Reported, cancellationToken);
        var beingWorkedOn = await active.CountAsync(
            c => c.Status == ComplaintStatus.Assigned || c.Status == ComplaintStatus.InProgress,
            cancellationToken);
        var resolved = await active.CountAsync(
            c => c.Status == ComplaintStatus.Resolved || c.Status == ComplaintStatus.Closed,
            cancellationToken);
        var total = awaitingReview + beingWorkedOn + resolved;
        var resolvedPercent = total == 0
            ? 0
            : (int)Math.Round(resolved * 100d / total, MidpointRounding.AwayFromZero);

        var seconds = await _closedAggregates.AverageClosureSecondsAsync(cancellationToken);
        double? averageHours = seconds is null
            ? null
            : Math.Round(seconds.Value / 3600d, 1, MidpointRounding.AwayFromZero);

        var categoryCount = await _db.Categories.AsNoTracking().CountAsync(cancellationToken);
        var zoneCount = _gazetteer.Zones.Count;

        return new PublicStatisticsResult(
            total,
            awaitingReview,
            beingWorkedOn,
            resolved,
            resolvedPercent,
            averageHours,
            categoryCount,
            zoneCount);
    }
}
