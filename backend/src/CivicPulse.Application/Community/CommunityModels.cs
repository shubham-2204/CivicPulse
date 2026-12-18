using CivicPulse.Application.Complaints;

namespace CivicPulse.Application.Community;

public sealed record CommunityCard(
    long ComplaintId,
    string Reference,
    string Title,
    CategoryRef Category,
    string Address,
    string ZoneCode,
    string Status,
    int ProgressPercent,
    int ReporterCount,
    int SupporterCount,
    string Priority,
    int? DistanceMeters,
    double Latitude,
    double Longitude,
    bool Mine,
    bool SupportedByMe);

public sealed record CommunityListResult(
    CommunityArea Area,
    IReadOnlyList<CommunityCard> Items);

public sealed record PublicTimelineItem(string EventCode, string Status, DateTime At);

public sealed record CommunityIssueSummary(
    long ComplaintId,
    string Reference,
    string Title,
    CategoryRef Category,
    string Address,
    string ZoneCode,
    string Status,
    int ProgressPercent,
    int ReporterCount,
    int SupporterCount,
    string Priority,
    int? DistanceMeters,
    double Latitude,
    double Longitude,
    bool Mine,
    bool SupportedByMe,
    DateTime CreatedAt,
    IReadOnlyList<PublicTimelineItem> PublicTimeline,
    bool CanOpenFullReport,
    bool CanSupport);
