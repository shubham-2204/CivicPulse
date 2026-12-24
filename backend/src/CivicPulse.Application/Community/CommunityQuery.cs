using CivicPulse.Application.Access;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Geography;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Community;

/// <summary>Shared community read for API-34 and API-35 (TRD §18.5, TA-03, TA-04).</summary>
public sealed class CommunityQuery
{
    private readonly IApplicationDbContext _db;
    private readonly ComplaintAccessPolicy _access;
    private readonly IReporterFingerprint _fingerprint;

    public CommunityQuery(
        IApplicationDbContext db,
        ComplaintAccessPolicy access,
        IReporterFingerprint fingerprint)
    {
        _db = db;
        _access = access;
        _fingerprint = fingerprint;
    }

    public async Task<CommunityListResult> ExecuteAsync(
        long userId,
        UserRole role,
        CommunityArea area,
        bool excludeOwn,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(area);

        var window = await _db.Complaints.AsNoTracking()
            .Where(c => c.DeletedAt == null && c.Status != ComplaintStatus.Rejected)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Take(CommunityWindow.MostRecentComplaints)
            .Select(c => new CommunityComplaintRow(
                c.Id,
                c.Reference,
                c.Title,
                c.Address,
                c.Latitude,
                c.Longitude,
                c.CategoryId,
                c.ReporterId,
                c.ReporterFingerprint,
                c.Status,
                c.ZoneCode,
                c.IssueRootId,
                c.CreatedAt,
                c.DeletedAt))
            .ToListAsync(cancellationToken);

        var fingerprint = _fingerprint.ForAccount(userId);
        if (excludeOwn)
        {
            window = window
                .Where(c => !IsOwn(userId, role, fingerprint, c))
                .ToList();
        }

        if (area.HasCentre)
        {
            var radiusMeters = area.RadiusKm * 1000d;
            window = window
                .Where(c => GeoDistance.MetresBetween(
                    area.Latitude!.Value,
                    area.Longitude!.Value,
                    c.Latitude,
                    c.Longitude) <= radiusMeters)
                .ToList();
        }

        var cards = await BuildCardsAsync(
            window, userId, role, fingerprint, area, cancellationToken);
        return new CommunityListResult(area, cards);
    }

    public async Task<CommunityIssueSummary> GetSummaryAsync(
        long complaintId,
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints.AsNoTracking()
            .Where(c => c.Id == complaintId)
            .Select(c => new CommunityComplaintRow(
                c.Id,
                c.Reference,
                c.Title,
                c.Address,
                c.Latitude,
                c.Longitude,
                c.CategoryId,
                c.ReporterId,
                c.ReporterFingerprint,
                c.Status,
                c.ZoneCode,
                c.IssueRootId,
                c.CreatedAt,
                c.DeletedAt))
            .SingleOrDefaultAsync(cancellationToken);
        if (complaint is null
            || complaint.DeletedAt is not null
            || complaint.Status == ComplaintStatus.Rejected)
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        var fingerprint = _fingerprint.ForAccount(userId);
        var area = new CommunityArea(null, null, CommunityArea.RadiusKmDefault, CommunityArea.City);
        var cards = await BuildCardsAsync(
            [complaint],
            userId,
            role,
            fingerprint,
            area,
            cancellationToken);

        var card = cards[0];

        var timeline = await PublicTimeline.LoadAsync(_db, complaint.Id, cancellationToken);

        var mine = card.Mine;
        var canOpenFullReport = role == UserRole.Administrator || mine;
        var canSupport = role == UserRole.Citizen
            && !mine
            && complaint.Status is not (ComplaintStatus.Closed or ComplaintStatus.Rejected)
            && !card.SupportedByMe;

        return new CommunityIssueSummary(
            card.ComplaintId,
            card.Reference,
            card.Title,
            card.Category,
            card.Address,
            card.ZoneCode,
            card.Status,
            card.ProgressPercent,
            card.ReporterCount,
            card.SupporterCount,
            card.Priority,
            card.DistanceMeters,
            card.Latitude,
            card.Longitude,
            card.Mine,
            card.SupportedByMe,
            complaint.CreatedAt,
            timeline,
            canOpenFullReport,
            canSupport);
    }

    private async Task<IReadOnlyList<CommunityCard>> BuildCardsAsync(
        IReadOnlyList<CommunityComplaintRow> complaints,
        long userId,
        UserRole role,
        string fingerprint,
        CommunityArea area,
        CancellationToken cancellationToken)
    {
        if (complaints.Count == 0)
        {
            return Array.Empty<CommunityCard>();
        }

        var roots = complaints
            .Select(c => c.IssueRootId ?? c.Id)
            .Distinct()
            .ToArray();
        var reporterCounts = await IssueReporterCounts.ForRootsAsync(_db, roots, cancellationToken);

        var ids = complaints.Select(c => c.Id).ToArray();
        var supporterCounts = await _db.ComplaintSupports.AsNoTracking()
            .Where(s => ids.Contains(s.ComplaintId))
            .GroupBy(s => s.ComplaintId)
            .Select(g => new { ComplaintId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ComplaintId, x => x.Count, cancellationToken);

        var supportedByMe = await _db.ComplaintSupports.AsNoTracking()
            .Where(s => s.CitizenId == userId && ids.Contains(s.ComplaintId))
            .Select(s => s.ComplaintId)
            .ToListAsync(cancellationToken);
        var supportedSet = supportedByMe.ToHashSet();

        var ranked = CommunityRanker.SelectRepresentatives(
            complaints,
            c => c.Id,
            c => c.Status,
            c => c.IssueRootId,
            c => reporterCounts.GetValueOrDefault(c.IssueRootId ?? c.Id),
            c => CommunitySupporterCount.ForComplaint(supporterCounts, c.Id));

        var categoryIds = ranked.Select(c => c.CategoryId).Distinct().ToArray();
        var categories = await _db.Categories.AsNoTracking()
            .Where(c => categoryIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        return ranked.Select(complaint =>
        {
            var category = categories[complaint.CategoryId];
            var root = complaint.IssueRootId ?? complaint.Id;
            var reporters = reporterCounts.GetValueOrDefault(root);
            int? distance = null;
            if (area.HasCentre)
            {
                distance = (int)Math.Round(
                    GeoDistance.MetresBetween(
                        area.Latitude!.Value,
                        area.Longitude!.Value,
                        complaint.Latitude,
                        complaint.Longitude),
                    MidpointRounding.AwayFromZero);
            }

            return new CommunityCard(
                complaint.Id,
                complaint.Reference,
                complaint.Title,
                new CategoryRef(category.Id, category.Code, category.Name),
                complaint.Address,
                complaint.ZoneCode,
                ComplaintStatusLiteral.ToLiteral(complaint.Status),
                ProgressPercent.For(complaint.Status),
                reporters,
                CommunitySupporterCount.ForComplaint(supporterCounts, complaint.Id),
                PriorityLiteral.ToLiteral(PriorityCalculator.For(reporters, complaint.Status)),
                distance,
                complaint.Latitude,
                complaint.Longitude,
                IsOwn(userId, role, fingerprint, complaint),
                supportedSet.Contains(complaint.Id));
        }).ToArray();
    }

    private bool IsOwn(long userId, UserRole role, string fingerprint, CommunityComplaintRow complaint)
    {
        if (_access.IsOwner(userId, role, complaint.ReporterId, complaint.ReporterFingerprint))
        {
            return true;
        }

        return string.Equals(complaint.ReporterFingerprint, fingerprint, StringComparison.Ordinal);
    }

    private sealed record CommunityComplaintRow(
        long Id,
        string Reference,
        string Title,
        string Address,
        double Latitude,
        double Longitude,
        long CategoryId,
        long ReporterId,
        string ReporterFingerprint,
        ComplaintStatus Status,
        string ZoneCode,
        long? IssueRootId,
        DateTime CreatedAt,
        DateTime? DeletedAt);
}
