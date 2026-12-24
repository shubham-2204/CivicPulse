using CivicPulse.Application.Administration;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Insights;

/// <summary>
/// Shared zone counts and department workload for insights and the administrator dashboard.
/// Query shape is unchanged; Phase 8 owns any later rewrite.
/// </summary>
internal static class ComplaintWorkloadQueries
{
    public static async Task<IReadOnlyList<ZoneCountItem>> ByZoneAsync(
        IQueryable<Complaint> active,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(active);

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

    public static async Task<IReadOnlyList<DepartmentWorkloadItem>> DepartmentWorkloadAsync(
        IApplicationDbContext db,
        IQueryable<Complaint> active,
        IQueryable<Complaint> boundedOpen,
        bool hasOpenWork,
        DateTime now,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(active);
        ArgumentNullException.ThrowIfNull(boundedOpen);

        var departments = await db.Departments.AsNoTracking()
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
        if (hasOpenWork)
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
}
