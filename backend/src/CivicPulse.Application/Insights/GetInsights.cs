using CivicPulse.Application.Administration;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Insights;

/// <summary>API-38 role-scoped insights (TRD §9.11, §17.4).</summary>
public sealed class GetInsights
{
    public const int OpenWorkMax = 5000;

    private static readonly ComplaintStatus[] _openStatuses =
    [
        ComplaintStatus.Reported,
        ComplaintStatus.Assigned,
        ComplaintStatus.InProgress,
    ];

    private readonly IApplicationDbContext _db;
    private readonly IClosedComplaintAggregates _closedAggregates;
    private readonly IReporterFingerprint _fingerprint;
    private readonly TimeProvider _timeProvider;

    public GetInsights(
        IApplicationDbContext db,
        IClosedComplaintAggregates closedAggregates,
        IReporterFingerprint fingerprint,
        TimeProvider timeProvider)
    {
        _db = db;
        _closedAggregates = closedAggregates;
        _fingerprint = fingerprint;
        _timeProvider = timeProvider;
    }

    public async Task<InsightsResult> ExecuteAsync(
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        var fingerprint = _fingerprint.ForAccount(userId);
        var (scope, active) = Scope(role, userId, fingerprint);
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var reported = await active.CountAsync(c => c.Status == ComplaintStatus.Reported, cancellationToken);
        var assigned = await active.CountAsync(c => c.Status == ComplaintStatus.Assigned, cancellationToken);
        var inProgress = await active.CountAsync(c => c.Status == ComplaintStatus.InProgress, cancellationToken);
        var resolved = await active.CountAsync(c => c.Status == ComplaintStatus.Resolved, cancellationToken);
        var closed = await active.CountAsync(c => c.Status == ComplaintStatus.Closed, cancellationToken);
        var rejected = await active.CountAsync(c => c.Status == ComplaintStatus.Rejected, cancellationToken);

        var openIds = await active
            .Where(c => _openStatuses.Contains(c.Status))
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Take(OpenWorkMax)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);
        var overdueCount = openIds.Count == 0
            ? 0
            : await active.CountAsync(
                c => openIds.Contains(c.Id) && c.DueAt < now, cancellationToken);

        var zones = await active
            .Where(c => c.ZoneCode != ZoneResolver.OtherZoneCode)
            .Select(c => c.ZoneCode)
            .Distinct()
            .CountAsync(cancellationToken);
        var averageHours = await AverageHoursAsync(role, userId, fingerprint, cancellationToken);
        var byCategory = await ByCategoryAsync(active, cancellationToken);
        var byZone = await ByZoneAsync(active, cancellationToken);
        IReadOnlyList<DepartmentWorkloadItem>? workload = null;
        if (role == UserRole.Administrator)
        {
            workload = await DepartmentWorkloadAsync(active, openIds, now, cancellationToken);
        }

        return new InsightsResult(
            scope,
            new StatusCounts(reported, assigned, inProgress, resolved, closed, rejected),
            overdueCount,
            zones,
            averageHours,
            byCategory,
            byZone,
            workload);
    }

    private (string Scope, IQueryable<Complaint> Active) Scope(
        UserRole role,
        long userId,
        string fingerprint)
    {
        return role switch
        {
            UserRole.Citizen => ("OWN", ComplaintScope.OwnActive(_db.Complaints.AsNoTracking(), userId, fingerprint)),
            UserRole.Officer => ("ASSIGNED", ComplaintScope.AssignedTo(_db.Complaints.AsNoTracking(), userId)),
            UserRole.Administrator => ("ALL", ComplaintScope.AllActive(_db.Complaints.AsNoTracking())),
            _ => throw new ForbiddenException(ErrorCodes.RoleNotAllowed),
        };
    }

    private async Task<double?> AverageHoursAsync(
        UserRole role,
        long userId,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        double? seconds = role switch
        {
            UserRole.Citizen => await _closedAggregates.AverageClosureSecondsForReporterAsync(
                userId, fingerprint, cancellationToken),
            UserRole.Officer => await _closedAggregates.AverageClosureSecondsForOfficerAsync(
                userId, cancellationToken),
            UserRole.Administrator => await _closedAggregates.AverageClosureSecondsAsync(cancellationToken),
            _ => null,
        };

        if (seconds is null)
        {
            return null;
        }

        return Math.Round(seconds.Value / 3600d, 1, MidpointRounding.AwayFromZero);
    }

    private async Task<IReadOnlyList<InsightsCategoryCount>> ByCategoryAsync(
        IQueryable<Complaint> active,
        CancellationToken cancellationToken)
    {
        var counts = await active
            .GroupBy(c => c.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        if (counts.Count == 0)
        {
            return Array.Empty<InsightsCategoryCount>();
        }

        var ids = counts.Select(x => x.CategoryId).ToArray();
        var categories = await _db.Categories.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        return counts
            .Select(x =>
            {
                var category = categories[x.CategoryId];
                return new InsightsCategoryCount(
                    new CategoryRef(category.Id, category.Code, category.Name),
                    x.Count);
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Category.Name, StringComparer.Ordinal)
            .ToArray();
    }

    private static async Task<IReadOnlyList<ZoneCountItem>> ByZoneAsync(
        IQueryable<Complaint> active,
        CancellationToken cancellationToken)
    {
        var rows = await active
            .GroupBy(c => c.ZoneCode)
            .Select(g => new { ZoneCode = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return rows
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.ZoneCode, StringComparer.Ordinal)
            .Select(x => new ZoneCountItem(x.ZoneCode, x.Count))
            .ToArray();
    }

    private async Task<IReadOnlyList<DepartmentWorkloadItem>> DepartmentWorkloadAsync(
        IQueryable<Complaint> active,
        List<long> openIds,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var departments = await _db.Departments.AsNoTracking()
            .Where(d => d.Enabled)
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        var closedByDept = await active
            .Where(c => c.Status == ComplaintStatus.Closed)
            .GroupBy(c => c.DepartmentId)
            .Select(g => new { DepartmentId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var closedMap = closedByDept.ToDictionary(x => x.DepartmentId, x => x.Count);

        Dictionary<long, (int Open, int Overdue)> openMap = [];
        if (openIds.Count > 0)
        {
            var boundedOpen = active.Where(c => openIds.Contains(c.Id));
            var openRows = await boundedOpen
                .GroupBy(c => c.DepartmentId)
                .Select(g => new
                {
                    DepartmentId = g.Key,
                    Open = g.Count(),
                    Overdue = g.Count(c => c.DueAt < now),
                })
                .ToListAsync(cancellationToken);
            openMap = openRows.ToDictionary(x => x.DepartmentId, x => (x.Open, x.Overdue));
        }

        return departments
            .Select(d =>
            {
                openMap.TryGetValue(d.Id, out var open);
                closedMap.TryGetValue(d.Id, out var closed);
                return new DepartmentWorkloadItem(
                    new DepartmentRef(d.Id, d.Code, d.Name),
                    open.Open,
                    open.Overdue,
                    closed);
            })
            .OrderByDescending(x => x.Open)
            .ThenBy(x => x.Department.Name, StringComparer.Ordinal)
            .ToArray();
    }
}
