using CivicPulse.Application.Complaints;

namespace CivicPulse.Api.Contracts;

public sealed class AssignBody
{
    public long? DepartmentId { get; set; }

    public long? OfficerId { get; set; }

    public string? Note { get; set; }
}

public sealed class SubmitComplaintForm
{
    public long? CategoryId { get; set; }

    public string? Title { get; set; }

    public string? Description { get; set; }

    public string? Address { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public bool? Anonymous { get; set; }

    public long? LinkedComplaintId { get; set; }

    public IFormFile? Photo { get; set; }
}

public sealed class NoteBody
{
    public string? Note { get; set; }
}

public sealed class ResolveComplaintForm
{
    public string? Note { get; set; }

    public IFormFile? Photo { get; set; }
}

public sealed record SimilarResponse(IReadOnlyList<SimilarComplaintItem> Items);

public sealed record SubmitResponse(
    long Id,
    string Reference,
    string Status,
    SubmitDepartment Department,
    DateTime DueAt);
