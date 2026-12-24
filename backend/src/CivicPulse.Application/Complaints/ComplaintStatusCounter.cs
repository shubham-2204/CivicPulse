using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>One <c>GROUP BY status</c> query for scoped complaint counts.</summary>
internal static class ComplaintStatusCounter
{
    public static async Task<StatusCounts> CountAsync(
        IQueryable<Complaint> scope,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var rows = await scope
            .GroupBy(c => c.Status)
            .Select(g => new StatusCountRow(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        return new StatusCounts(
            CountOf(rows, ComplaintStatus.Reported),
            CountOf(rows, ComplaintStatus.Assigned),
            CountOf(rows, ComplaintStatus.InProgress),
            CountOf(rows, ComplaintStatus.Resolved),
            CountOf(rows, ComplaintStatus.Closed),
            CountOf(rows, ComplaintStatus.Rejected));
    }

    public static int Total(StatusCounts counts) =>
        counts.Reported
        + counts.Assigned
        + counts.InProgress
        + counts.Resolved
        + counts.Closed
        + counts.Rejected;

    private static int CountOf(IReadOnlyList<StatusCountRow> rows, ComplaintStatus status)
    {
        foreach (var row in rows)
        {
            if (row.Status == status)
            {
                return row.Count;
            }
        }

        return 0;
    }

    private sealed record StatusCountRow(ComplaintStatus Status, int Count);
}
