using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Domain.Entities;

/// <summary>
/// Complaint aggregate root (DATABASE_SCHEMA §8.5) with guarded lifecycle methods (TRD §14.4; PRD §8.6).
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

    public bool IsDeleted => DeletedAt is not null;

    /// <summary>T-01 create path (TRD §14.6).</summary>
    public static Complaint CreateReported(
        string reference,
        NewComplaintDetails details,
        long departmentId,
        long reporterId,
        string reporterFingerprint,
        string zoneCode,
        DateTime dueAtUtc,
        DateTime createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.Description);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.Address);
        ArgumentException.ThrowIfNullOrWhiteSpace(reporterFingerprint);
        ArgumentException.ThrowIfNullOrWhiteSpace(zoneCode);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(details.CategoryId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(departmentId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reporterId);

        var now = Utc(createdAtUtc);
        return new Complaint
        {
            Reference = reference.Trim(),
            Title = details.Title.Trim(),
            Description = details.Description.Trim(),
            Address = details.Address.Trim(),
            Latitude = details.Latitude,
            Longitude = details.Longitude,
            CategoryId = details.CategoryId,
            DepartmentId = departmentId,
            ReporterId = reporterId,
            ReporterFingerprint = reporterFingerprint,
            Anonymous = details.Anonymous,
            Status = ComplaintStatus.Reported,
            AssignedOfficerId = null,
            ZoneCode = zoneCode.Trim(),
            DueAt = Utc(dueAtUtc),
            IssueRootId = null,
            CreatedAt = now,
            UpdatedAt = now,
            ResolvedAt = null,
            ClosedAt = null,
            DeletedAt = null,
        };
    }

    /// <summary>TD-42: set after insert (self id or linked issue root).</summary>
    public void SetIssueRootId(long issueRootId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(issueRootId);
        IssueRootId = issueRootId;
    }

    /// <summary>T-02 / T-03 — assign or reassign (event code follows current status).</summary>
    public ComplaintTransition Assign(long departmentId, long officerId, DateTime utcNow)
    {
        EnsureNotDeleted();
        var action = Status == ComplaintStatus.Assigned
            ? ComplaintAction.Reassign
            : ComplaintAction.Assign;
        var transition = ComplaintStateMachine.Require(action, Status);

        DepartmentId = departmentId;
        AssignedOfficerId = officerId;
        Status = transition.ToStatus;
        Touch(utcNow, transition.TouchUpdatedAt);
        return transition;
    }

    public ComplaintTransition Reject(DateTime utcNow)
    {
        EnsureNotDeleted();
        var transition = ComplaintStateMachine.Require(ComplaintAction.Reject, Status);
        Status = transition.ToStatus;
        AssignedOfficerId = null;
        Touch(utcNow, transition.TouchUpdatedAt);
        return transition;
    }

    public ComplaintTransition StartWork(DateTime utcNow)
    {
        EnsureNotDeleted();
        var transition = ComplaintStateMachine.Require(ComplaintAction.StartWork, Status);
        Status = transition.ToStatus;
        Touch(utcNow, transition.TouchUpdatedAt);
        return transition;
    }

    public ComplaintTransition PostProgress(DateTime utcNow)
    {
        EnsureNotDeleted();
        var transition = ComplaintStateMachine.Require(ComplaintAction.PostProgress, Status);
        // Progress does not change status or updated_at (TRD §14.4 T-06).
        _ = utcNow;
        return transition;
    }

    public ComplaintTransition Resolve(DateTime utcNow)
    {
        EnsureNotDeleted();
        var transition = ComplaintStateMachine.Require(ComplaintAction.Resolve, Status);
        var now = Utc(utcNow);
        Status = transition.ToStatus;
        ResolvedAt = now;
        Touch(now, transition.TouchUpdatedAt);
        return transition;
    }

    public ComplaintTransition Confirm(DateTime utcNow)
    {
        EnsureNotDeleted();
        var transition = ComplaintStateMachine.Require(ComplaintAction.Confirm, Status);
        var now = Utc(utcNow);
        Status = transition.ToStatus;
        ClosedAt = now;
        Touch(now, transition.TouchUpdatedAt);
        return transition;
    }

    public ComplaintTransition Reopen(DateTime utcNow)
    {
        EnsureNotDeleted();
        var transition = ComplaintStateMachine.Require(ComplaintAction.Reopen, Status);
        Status = transition.ToStatus;
        ResolvedAt = null;
        Touch(utcNow, transition.TouchUpdatedAt);
        return transition;
    }

    public ComplaintTransition SoftDelete(DateTime utcNow)
    {
        EnsureNotDeleted();
        var transition = ComplaintStateMachine.Require(ComplaintAction.SoftDelete, Status);
        DeletedAt = Utc(utcNow);
        Touch(utcNow, transition.TouchUpdatedAt);
        return transition;
    }

    public ComplaintTransition Restore(DateTime utcNow)
    {
        if (!IsDeleted)
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        var transition = ComplaintStateMachine.Require(ComplaintAction.Restore, Status);
        DeletedAt = null;
        Touch(utcNow, transition.TouchUpdatedAt);
        return transition;
    }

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
        return CreateForLifecycleTests(
            ComplaintStatus.Reported,
            id,
            reporterId,
            reporterFingerprint,
            assignedOfficerId,
            deletedAt);
    }

    internal static Complaint CreateForLifecycleTests(
        ComplaintStatus status,
        long id = 1,
        long reporterId = 10,
        string reporterFingerprint = "fingerprint",
        long? assignedOfficerId = null,
        DateTime? deletedAt = null,
        DateTime? resolvedAt = null,
        DateTime? closedAt = null,
        long departmentId = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reporterFingerprint);

        if (status is ComplaintStatus.Assigned
            or ComplaintStatus.InProgress
            or ComplaintStatus.Resolved
            or ComplaintStatus.Closed)
        {
            assignedOfficerId ??= 20;
        }
        // Reported/Rejected normally have no officer; keep an explicit id for access-policy seams.

        if (status is ComplaintStatus.Resolved or ComplaintStatus.Closed)
        {
            resolvedAt ??= DateTime.UnixEpoch;
        }
        else
        {
            resolvedAt = null;
        }

        if (status == ComplaintStatus.Closed)
        {
            closedAt ??= DateTime.UnixEpoch;
        }
        else
        {
            closedAt = null;
        }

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
            DepartmentId = departmentId,
            ReporterId = reporterId,
            ReporterFingerprint = reporterFingerprint,
            Anonymous = false,
            Status = status,
            AssignedOfficerId = assignedOfficerId,
            ZoneCode = "Z1",
            DueAt = DateTime.UnixEpoch,
            CreatedAt = DateTime.UnixEpoch,
            UpdatedAt = DateTime.UnixEpoch,
            ResolvedAt = resolvedAt,
            ClosedAt = closedAt,
            DeletedAt = deletedAt,
        };
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }
    }

    private void Touch(DateTime utcNow, bool touchUpdatedAt)
    {
        if (touchUpdatedAt)
        {
            UpdatedAt = Utc(utcNow);
        }
    }

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
