namespace CivicPulse.Domain.Entities;

/// <summary>
/// Complaint aggregate root columns (DATABASE_SCHEMA §8.5).
/// Guarded lifecycle methods arrive in Phase 5; private setters only here (IMP-053).
/// </summary>
public sealed class Complaint
{
    private Complaint()
    {
    }

    public long Id { get; private set; }

    public string Reference { get; private set; } = null!;

    public string Title { get; private set; } = null!;

    public string Description { get; private set; } = null!;

    public string Address { get; private set; } = null!;

    public double Latitude { get; private set; }

    public double Longitude { get; private set; }

    public long CategoryId { get; private set; }

    public long DepartmentId { get; private set; }

    public long ReporterId { get; private set; }

    /// <summary>HMAC fingerprint; never projected into DTOs or logs (NFR-SEC-15).</summary>
    public string ReporterFingerprint { get; private set; } = null!;

    public bool Anonymous { get; private set; }

    public ComplaintStatus Status { get; private set; }

    public long? AssignedOfficerId { get; private set; }

    public string ZoneCode { get; private set; } = null!;

    public DateTime DueAt { get; private set; }

    public long? IssueRootId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? ResolvedAt { get; private set; }

    public DateTime? ClosedAt { get; private set; }

    public DateTime? DeletedAt { get; private set; }
}
