using CivicPulse.Application.Complaints;

namespace CivicPulse.Application.Administration;

public sealed record OfficerDashboardTiles(
    int NewAssignments,
    int InProgress,
    int AwaitingCitizenCheck,
    int Overdue,
    int VerifiedClosed,
    double? AverageHoursToClosure);

public sealed record OfficerDashboardResult(
    OfficerDashboardTiles Tiles,
    IReadOnlyList<ComplaintListItem> NeedsAttention,
    IReadOnlyList<ComplaintListItem> Latest);
