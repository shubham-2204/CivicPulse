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

    /// <summary>
    /// Seam for access-policy and mapping tests until Phase 5 lifecycle factories exist.
    /// </summary>
    internal static Complaint CreateForTests(
        long id,
        long reporterId,
        string reporterFingerprint,
        long? assignedOfficerId = null,
        DateTime? deletedAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reporterFingerprint);

        return new Complaint
        {
            Id = id,
            Reference = "CP-TEST-" + id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Title = "Test complaint",
            Description = "Test complaint description",
            Address = "Test address line",
            Latitude = 26.9,
            Longitude = 75.8,
            CategoryId = 1,
            DepartmentId = 1,
            ReporterId = reporterId,
            ReporterFingerprint = reporterFingerprint,
            Anonymous = false,
            Status = ComplaintStatus.Reported,
            AssignedOfficerId = assignedOfficerId,
            ZoneCode = "Z1",
            DueAt = DateTime.UnixEpoch,
            CreatedAt = DateTime.UnixEpoch,
            UpdatedAt = DateTime.UnixEpoch,
            DeletedAt = deletedAt,
        };
    }
}
