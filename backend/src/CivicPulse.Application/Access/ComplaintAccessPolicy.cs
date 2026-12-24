using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.Application.Access;

/// <summary>
/// Object-level complaint access (TRD §10.4). Answers who; the state machine answers when.
/// </summary>
public sealed class ComplaintAccessPolicy
{
    private readonly IReporterFingerprint _fingerprint;

    public ComplaintAccessPolicy(IReporterFingerprint fingerprint)
    {
        _fingerprint = fingerprint;
    }

    public static bool Exists(Complaint? complaint) =>
        complaint is not null && complaint.DeletedAt is null;

    public bool IsOwner(long userId, UserRole role, Complaint complaint)
    {
        ArgumentNullException.ThrowIfNull(complaint);
        return IsOwner(userId, role, complaint.ReporterId, complaint.ReporterFingerprint);
    }

    public bool IsOwner(long userId, UserRole role, long reporterId, string reporterFingerprint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reporterFingerprint);

        if (role != UserRole.Citizen)
        {
            return false;
        }

        if (reporterId == userId)
        {
            return true;
        }

        return string.Equals(
            reporterFingerprint,
            _fingerprint.ForAccount(userId),
            StringComparison.Ordinal);
    }

    public static bool IsAssignedOfficer(long userId, UserRole role, Complaint complaint)
    {
        ArgumentNullException.ThrowIfNull(complaint);

        return role == UserRole.Officer
            && complaint.AssignedOfficerId == userId;
    }

    public bool CanRead(long userId, UserRole role, Complaint complaint)
    {
        ArgumentNullException.ThrowIfNull(complaint);

        if (role == UserRole.Administrator)
        {
            return true;
        }

        return IsOwner(userId, role, complaint)
            || IsAssignedOfficer(userId, role, complaint);
    }

    /// <summary>
    /// Missing or deleted → <see cref="ErrorCodes.ReportNotFound"/>;
    /// existing but not readable → <see cref="ErrorCodes.ReportNotAvailable"/>.
    /// </summary>
    public void EnsureCanRead(long userId, UserRole role, Complaint? complaint)
    {
        if (!Exists(complaint))
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        if (!CanRead(userId, role, complaint!))
        {
            throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
        }
    }
}
