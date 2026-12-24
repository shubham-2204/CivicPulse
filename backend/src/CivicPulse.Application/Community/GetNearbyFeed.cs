using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Community;

/// <summary>API-35 nearby feed (TRD §9.10).</summary>
public sealed class GetNearbyFeed
{
    private readonly IApplicationDbContext _db;
    private readonly CommunityQuery _query;

    public GetNearbyFeed(IApplicationDbContext db, CommunityQuery query)
    {
        _db = db;
        _query = query;
    }

    public async Task<CommunityListResult> ExecuteAsync(
        long userId,
        UserRole role,
        string? lat,
        string? lon,
        string? radiusKm,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.AsNoTracking()
            .SingleAsync(u => u.Id == userId, cancellationToken);
        var area = CommunityAreaResolver.Resolve(
            lat, lon, radiusKm, user.HomeLatitude, user.HomeLongitude);
        return await _query.ExecuteAsync(
            userId, role, area, excludeOwn: true, cancellationToken);
    }
}
