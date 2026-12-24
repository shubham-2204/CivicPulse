using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>
/// Distinct reporter fingerprints on each issue root. Deleted and rejected
/// complaints are excluded (TRD §18.2, §18.5).
/// </summary>
internal static class IssueReporterCounts
{
    public static async Task<Dictionary<long, int>> ForRootsAsync(
        IApplicationDbContext db,
        long[] roots,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(roots);

        if (roots.Length == 0)
        {
            return [];
        }

        var rows = await db.Complaints.AsNoTracking()
            .Where(c => c.DeletedAt == null && c.Status != ComplaintStatus.Rejected)
            .Where(c =>
                (c.IssueRootId != null && roots.Contains(c.IssueRootId.Value))
                || (c.IssueRootId == null && roots.Contains(c.Id)))
            .Select(c => new { Root = c.IssueRootId ?? c.Id, c.ReporterFingerprint })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.Root)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.ReporterFingerprint).Distinct(StringComparer.Ordinal).Count());
    }
}
