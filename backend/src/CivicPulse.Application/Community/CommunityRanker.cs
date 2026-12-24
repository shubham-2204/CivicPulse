using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Community;

/// <summary>Ranks community complaints and keeps one representative per issue (BR-COM-02, BR-COM-03).</summary>
public static class CommunityRanker
{
    public static IReadOnlyList<T> SelectRepresentatives<T>(
        IEnumerable<T> complaints,
        Func<T, long> id,
        Func<T, ComplaintStatus> status,
        Func<T, long?> issueRootId,
        Func<T, int> reporterCount,
        Func<T, int> supporterCount)
    {
        ArgumentNullException.ThrowIfNull(complaints);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(issueRootId);
        ArgumentNullException.ThrowIfNull(reporterCount);
        ArgumentNullException.ThrowIfNull(supporterCount);

        var ranked = complaints
            .OrderBy(item => status(item) == ComplaintStatus.Closed ? 1 : 0)
            .ThenByDescending(reporterCount)
            .ThenByDescending(supporterCount)
            .ThenByDescending(id)
            .ToList();

        var seen = new HashSet<long>();
        var representatives = new List<T>();
        foreach (var item in ranked)
        {
            var root = issueRootId(item) ?? id(item);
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
