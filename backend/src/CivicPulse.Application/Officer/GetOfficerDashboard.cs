using CivicPulse.Application.Complaints;
using CivicPulse.Application.Insights;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Officer;

/// <summary>API-40 officer dashboard (TRD §9.11, §17.4, §17.5).</summary>
public sealed class GetOfficerDashboard
{
    public const int OpenWorkMax = 5000;

    private static readonly ComplaintStatus[] _openStatuses =
    [
        ComplaintStatus.Assigned,
        ComplaintStatus.InProgress,
    ];

    private readonly IApplicationDbContext _db;
    private readonly IClosedComplaintAggregates _closedAggregates;
    private readonly TimeProvider _timeProvider;

    public GetOfficerDashboard(
        IApplicationDbContext db,
        IClosedComplaintAggregates closedAggregates,
        TimeProvider timeProvider)
    {
        _db = db;
        _closedAggregates = closedAggregates;
        _timeProvider = timeProvider;
    }

    public async Task<OfficerDashboardResult> ExecuteAsync(
        long officerId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Officer)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var assigned = ComplaintScope.AssignedTo(_db.Complaints.AsNoTracking(), officerId);

        var newAssignments = await assigned.CountAsync(
            c => c.Status == ComplaintStatus.Assigned, cancellationToken);
        var inProgress = await assigned.CountAsync(
            c => c.Status == ComplaintStatus.InProgress, cancellationToken);
        var awaitingCitizenCheck = await assigned.CountAsync(
            c => c.Status == ComplaintStatus.Resolved, cancellationToken);
        var verifiedClosed = await assigned.CountAsync(
            c => c.Status == ComplaintStatus.Closed, cancellationToken);
        var averageHours = await AverageHoursToClosureAsync(officerId, cancellationToken);

        var openIds = await assigned
            .Where(c => _openStatuses.Contains(c.Status))
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Take(OpenWorkMax)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var boundedOpen = openIds.Count == 0
            ? assigned.Where(_ => false)
            : assigned.Where(c => openIds.Contains(c.Id));

        var overdue = openIds.Count == 0
            ? 0
            : await boundedOpen.CountAsync(c => c.DueAt < now, cancellationToken);

        var attentionRows = openIds.Count == 0
            ? []
            : await boundedOpen
                .Where(c => c.DueAt < now)
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .Take(5)
                .ToListAsync(cancellationToken);

        var latestRows = await assigned
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Take(6)
            .ToListAsync(cancellationToken);

        var needsAttention = await ComplaintListHydrator.MapAsync(
            _db, attentionRows, now, cancellationToken);
        var latest = await ComplaintListHydrator.MapAsync(
            _db, latestRows, now, cancellationToken);

        return new OfficerDashboardResult(
            new OfficerDashboardTiles(
                newAssignments,
                inProgress,
                awaitingCitizenCheck,
                overdue,
                verifiedClosed,
                averageHours),
            needsAttention,
            latest);
    }

    private async Task<double?> AverageHoursToClosureAsync(
        long officerId,
        CancellationToken cancellationToken)
    {
        var averageSeconds = await _closedAggregates.AverageClosureSecondsForOfficerAsync(
            officerId,
            cancellationToken);
        if (averageSeconds is null)
        {
            return null;
        }

        return Math.Round(averageSeconds.Value / 3600d, 1, MidpointRounding.AwayFromZero);
    }
}
