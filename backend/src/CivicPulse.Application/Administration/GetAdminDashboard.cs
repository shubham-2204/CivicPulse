using CivicPulse.Application.Complaints;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Administration;

/// <summary>API-39 administrator dashboard (TRD §9.11, §17.4, §17.5).</summary>
public sealed class GetAdminDashboard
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
    private readonly TimeProvider _timeProvider;

    public GetAdminDashboard(
        IApplicationDbContext db,
        IClosedComplaintAggregates closedAggregates,
        TimeProvider timeProvider)
    {
        _db = db;
        _closedAggregates = closedAggregates;
        _timeProvider = timeProvider;
    }

    public async Task<AdminDashboardResult> ExecuteAsync(
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Administrator)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var active = ComplaintScope.AllActive(_db.Complaints.AsNoTracking());

        var all = await active.CountAsync(cancellationToken);
        var awaitingCount = await active.CountAsync(
            c => c.Status == ComplaintStatus.Reported, cancellationToken);
        var assignedOrInProgress = await active.CountAsync(
            c => c.Status == ComplaintStatus.Assigned || c.Status == ComplaintStatus.InProgress,
            cancellationToken);
        var verifiedClosed = await active.CountAsync(
            c => c.Status == ComplaintStatus.Closed, cancellationToken);
        var activeOfficers = await _db.Users.AsNoTracking()
            .CountAsync(u => u.Role == UserRole.Officer && u.Enabled, cancellationToken);

        var averageHours = await AverageHoursToClosureAsync(cancellationToken);

        var openIds = await active
            .Where(c => _openStatuses.Contains(c.Status))
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Take(OpenWorkMax)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var boundedOpen = openIds.Count == 0
            ? active.Where(_ => false)
            : active.Where(c => openIds.Contains(c.Id));

        var overdueTotal = openIds.Count == 0
            ? 0
            : await boundedOpen.CountAsync(c => c.DueAt < now, cancellationToken);

        var awaitingRows = await active
            .Where(c => c.Status == ComplaintStatus.Reported)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Take(6)
            .ToListAsync(cancellationToken);

        var overdueRows = openIds.Count == 0
            ? []
            : await boundedOpen
                .Where(c => c.DueAt < now)
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .Take(6)
                .ToListAsync(cancellationToken);

        var awaitingItems = await ComplaintListHydrator.MapAsync(
            _db, awaitingRows, now, cancellationToken);
        var overdueItems = await ComplaintListHydrator.MapAsync(
            _db, overdueRows, now, cancellationToken);

        var workload = await DepartmentWorkloadAsync(
            active, boundedOpen, openIds.Count, now, cancellationToken);
        var byZone = await ByZoneAsync(active, cancellationToken);
        var topServices = await TopServicesAsync(active, cancellationToken);

        return new AdminDashboardResult(
            new AdminDashboardTiles(
                all,
                awaitingCount,
                assignedOrInProgress,
                overdueTotal,
                verifiedClosed,
                averageHours,
                activeOfficers),
            awaitingItems,
            workload,
            overdueItems,
            overdueTotal,
            byZone,
            topServices);
    }

    private async Task<double?> AverageHoursToClosureAsync(CancellationToken cancellationToken)
    {
        var averageSeconds = await _closedAggregates.AverageClosureSecondsAsync(cancellationToken);
        if (averageSeconds is null)
        {
            return null;
        }

        return Math.Round(averageSeconds.Value / 3600d, 1, MidpointRounding.AwayFromZero);
    }

    private async Task<IReadOnlyList<DepartmentWorkloadItem>> DepartmentWorkloadAsync(
        IQueryable<Complaint> active,
        IQueryable<Complaint> boundedOpen,
        int openCount,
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
        if (openCount > 0)
        {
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

    private async Task<IReadOnlyList<TopServiceItem>> TopServicesAsync(
        IQueryable<Complaint> active,
        CancellationToken cancellationToken)
    {
        var counts = await active
            .GroupBy(c => c.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var top = counts
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.CategoryId)
            .Take(8)
            .ToArray();

        if (top.Length == 0)
        {
            return Array.Empty<TopServiceItem>();
        }

        var ids = top.Select(x => x.CategoryId).ToArray();
        var categories = await _db.Categories.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        return top
            .Select(x =>
            {
                var category = categories[x.CategoryId];
                return new TopServiceItem(
                    new CategoryRef(category.Id, category.Code, category.Name),
                    x.Count);
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Category.Name, StringComparer.Ordinal)
            .ToArray();
    }
}
