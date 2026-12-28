using System.Text.Json.Serialization;
using CivicPulse.Application.Complaints;

namespace CivicPulse.Application.Insights;

public sealed record DepartmentWorkloadItem(
    DepartmentRef Department,
    int Open,
    int Overdue,
    int Closed);

public sealed record ZoneCountItem(string ZoneCode, int Count);

public sealed record InsightsCategoryCount(CategoryRef Category, int Count);

public sealed record InsightsResult(
    string Scope,
    StatusCounts StatusCounts,
    int OverdueCount,
    int ZonesWithComplaints,
    double? AverageHoursToClosure,
    IReadOnlyList<InsightsCategoryCount> ByCategory,
    IReadOnlyList<ZoneCountItem> ByZone,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<DepartmentWorkloadItem>? DepartmentWorkload);
