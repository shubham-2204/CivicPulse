using CivicPulse.Application.Complaints;

namespace CivicPulse.Api.Contracts;

public sealed record AssignComplaintRequest(long? DepartmentId, long? OfficerId, string? Note);

public sealed record SubmitComplaintForm
{
    public long? CategoryId { get; init; }

    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Address { get; init; }

    public double? Latitude { get; init; }

    public double? Longitude { get; init; }

    public bool? Anonymous { get; init; }

    public long? LinkedComplaintId { get; init; }

    public IFormFile? Photo { get; init; }
}

public sealed record ComplaintNoteRequest(string? Note);

public sealed record ResolveComplaintForm
{
    public string? Note { get; init; }

    public IFormFile? Photo { get; init; }
}

public sealed record SimilarComplaintsResponse(IReadOnlyList<SimilarComplaintItem> Items);

public sealed record SubmitComplaintResponse(
    long Id,
    string Reference,
    string Status,
    SubmitDepartment Department,
    DateTime DueAt);

public sealed record MyComplaintsResponse(PageResult<ComplaintListItem> Page, StatusCounts Counts);

public sealed record EvidenceView(
    long Id,
    string Purpose,
    string ContentType,
    int Width,
    int Height,
    DateTime CreatedAt,
    string Url);

public sealed record ComplaintDetailView(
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
    IReadOnlyList<EvidenceView> Evidence,
    IReadOnlyList<TimelineEventItem> Timeline,
    IReadOnlyList<string> Actions);
