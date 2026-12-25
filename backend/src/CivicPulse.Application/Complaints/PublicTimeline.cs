using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>Public timeline item: event code, resulting status and time only.</summary>
public sealed record PublicTimelineItem(string EventCode, string Status, DateTime At);

/// <summary>
/// Public timeline projection shared by public tracking and the community issue summary.
/// </summary>
public static class PublicTimeline
{
    public static async Task<IReadOnlyList<PublicTimelineItem>> LoadAsync(
        IApplicationDbContext db,
        long complaintId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        var events = await db.ComplaintEvents.AsNoTracking()
            .Where(e => e.ComplaintId == complaintId)
            .Where(e => e.EventCode != ComplaintEventCode.Deleted
                && e.EventCode != ComplaintEventCode.Restored)
            .OrderBy(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        return events
            .Select(e => new PublicTimelineItem(
                ComplaintEventCodeLiteral.ToLiteral(e.EventCode),
                ComplaintStatusLiteral.ToLiteral(e.ToStatus),
                e.CreatedAt))
            .ToArray();
    }
}
