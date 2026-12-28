namespace CivicPulse.Application.Insights;

public sealed record PublicStatisticsResult(
    int Total,
    int AwaitingReview,
    int BeingWorkedOn,
    int Resolved,
    int ResolvedPercent,
    double? AverageHoursToClosure,
    int CategoryCount,
    int ZoneCount);

public sealed record PublicNamedItem(string Name);

public sealed record PublicTrackingResult(
    string Reference,
    string Title,
    PublicNamedItem Category,
    PublicNamedItem Department,
    string Status,
    string ZoneCode,
    string Address,
    DateTime CreatedAt,
    DateTime DueAt,
    bool Overdue,
    DateTime UpdatedAt,
    IReadOnlyList<CivicPulse.Application.Complaints.PublicTimelineItem> Timeline);
