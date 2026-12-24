using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Community;

/// <summary>API-36 community issue summary (TRD §9.10).</summary>
public sealed class GetCommunityIssueSummary
{
    private readonly CommunityQuery _query;

    public GetCommunityIssueSummary(CommunityQuery query)
    {
        _query = query;
    }

    public Task<CommunityIssueSummary> ExecuteAsync(
        long complaintId,
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default) =>
        _query.GetSummaryAsync(complaintId, userId, role, cancellationToken);
}
