using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Community;

/// <summary>Ranks community complaints and keeps one representative per issue (BR-COM-02, BR-COM-03).</summary>
public static class CommunityRanker
{
    public static IReadOnlyList<T> SelectRepresentatives<T>(
        IEnumerable<T> complaints,
        Func<T, Complaint> complaint,
        Func<T, int> reporterCount,
        Func<T, int> supporterCount)
    {
        ArgumentNullException.ThrowIfNull(complaints);
        ArgumentNullException.ThrowIfNull(complaint);
        ArgumentNullException.ThrowIfNull(reporterCount);
        ArgumentNullException.ThrowIfNull(supporterCount);

        var ranked = complaints
            .OrderBy(item => complaint(item).Status == ComplaintStatus.Closed ? 1 : 0)
            .ThenByDescending(reporterCount)
            .ThenByDescending(supporterCount)
            .ThenByDescending(item => complaint(item).Id)
            .ToList();

        var seen = new HashSet<long>();
        var representatives = new List<T>();
        foreach (var item in ranked)
        {
            var root = complaint(item).IssueRootId ?? complaint(item).Id;
            if (!seen.Add(root))
            {
                continue;
            }

            representatives.Add(item);
            if (representatives.Count == CommunityWindow.MaxIssueCards)
            {
                break;
            }
        }

        return representatives;
    }
}
