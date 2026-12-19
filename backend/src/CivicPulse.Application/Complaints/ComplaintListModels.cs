using System.Text.Json.Serialization;

namespace CivicPulse.Application.Complaints;

public sealed record CategoryRef(long Id, string Code, string Name);

public sealed record DepartmentRef(long Id, string Code, string Name);

public sealed record ComplaintListItem(
    long Id,
    string Reference,
    string Title,
    string Address,
    string Status,
    bool Overdue,
    DateTime DueAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    CategoryRef Category,
    DepartmentRef Department,
    string ZoneCode,
    bool Anonymous,
    string? AssignedOfficerName);

public sealed record PageResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);

public sealed record StatusCounts(
    [property: JsonPropertyName("REPORTED")] int Reported,
    [property: JsonPropertyName("ASSIGNED")] int Assigned,
    [property: JsonPropertyName("IN_PROGRESS")] int InProgress,
    [property: JsonPropertyName("RESOLVED")] int Resolved,
    [property: JsonPropertyName("CLOSED")] int Closed,
    [property: JsonPropertyName("REJECTED")] int Rejected);

public sealed record MyComplaintsResult(PageResult<ComplaintListItem> Page, StatusCounts Counts);

public sealed record DeletedComplaintListItem(
    long Id,
    string Reference,
    string Title,
    string Address,
    DateTime DeletedAt);

public sealed record EvidenceItem(
    long Id,
    string Purpose,
    string ContentType,
    int Width,
    int Height,
    DateTime CreatedAt,
    string Url);

public sealed record TimelineEventItem(
    long Id,
    string EventCode,
    string ToStatus,
    string? Note,
    string NoteKind,
    string? SubjectName,
    string ActorName,
    bool ActorIsAnonymous,
    DateTime CreatedAt);

public sealed record ComplaintDetailResult(
    long Id,
    string Reference,
    string Title,
    string Address,
    string Status,
    bool Overdue,
    DateTime DueAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    CategoryRef Category,
    DepartmentRef Department,
    string ZoneCode,
    bool Anonymous,
    string? AssignedOfficerName,
    string Description,
    double Latitude,
    double Longitude,
    string ReportedBy,
    DateTime? ResolvedAt,
    DateTime? ClosedAt,
    IReadOnlyList<EvidenceItem> Evidence,
    IReadOnlyList<TimelineEventItem> Timeline,
    IReadOnlyList<string> Actions);

public sealed record ComplaintActionResult(
    long Id,
    string Status,
    DateTime UpdatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? Deleted = null);
