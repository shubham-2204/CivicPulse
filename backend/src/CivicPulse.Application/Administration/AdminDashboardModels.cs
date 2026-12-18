using CivicPulse.Application.Complaints;

namespace CivicPulse.Application.Administration;

public sealed record AdminDashboardTiles(
    int All,
    int AwaitingReview,
    int AssignedOrInProgress,
    int Overdue,
    int VerifiedClosed,
    double? AverageHoursToClosure,
    int ActiveOfficers);

public sealed record DepartmentWorkloadItem(
    DepartmentRef Department,
    int Open,
    int Overdue,
    int Closed);

public sealed record ZoneCountItem(string ZoneCode, int Count);

public sealed record TopServiceItem(CategoryRef Category, int Count);

public sealed record AdminDashboardResult(
    AdminDashboardTiles Tiles,
    IReadOnlyList<ComplaintListItem> AwaitingReview,
    IReadOnlyList<DepartmentWorkloadItem> DepartmentWorkload,
    IReadOnlyList<ComplaintListItem> Overdue,
    int OverdueTotal,
    IReadOnlyList<ZoneCountItem> ByZone,
    IReadOnlyList<TopServiceItem> TopServices);
