using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>Maps complaint rows to list items with category, department and officer names.</summary>
internal static class ComplaintListHydrator
{
    public static async Task<IReadOnlyList<ComplaintListItem>> MapAsync(
        IApplicationDbContext db,
        IReadOnlyList<Complaint> rows,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(rows);

        if (rows.Count == 0)
        {
            return Array.Empty<ComplaintListItem>();
        }

        var categoryIds = rows.Select(r => r.CategoryId).Distinct().ToArray();
        var departmentIds = rows.Select(r => r.DepartmentId).Distinct().ToArray();
        var officerIds = rows
            .Where(r => r.AssignedOfficerId is not null)
            .Select(r => r.AssignedOfficerId!.Value)
            .Distinct()
            .ToArray();

        var categories = await db.Categories.AsNoTracking()
            .Where(c => categoryIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);
        var departments = await db.Departments.AsNoTracking()
            .Where(d => departmentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, cancellationToken);
        var officers = officerIds.Length == 0
            ? new Dictionary<long, string>()
            : await db.Users.AsNoTracking()
                .Where(u => officerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.DisplayName, cancellationToken);

        return rows.Select(row =>
        {
            var category = categories[row.CategoryId];
            var department = departments[row.DepartmentId];
            string? officerName = null;
            if (row.AssignedOfficerId is long oid)
            {
                officers.TryGetValue(oid, out officerName);
            }

            return ComplaintListMapper.ToListItem(row, category, department, officerName, nowUtc);
        }).ToArray();
    }
}
