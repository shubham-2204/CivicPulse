using CivicPulse.Application.Access;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>Citizen confirm of a resolved complaint.</summary>
public sealed class ConfirmComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly ComplaintAccessPolicy _access;
    private readonly IApplicationDbContext _db;
    private readonly EnsureAnonymousAccount _anonymous;
    private readonly TimeProvider _timeProvider;

    public ConfirmComplaint(
        ComplaintLockService locks,
        ComplaintAccessPolicy access,
        IApplicationDbContext db,
        EnsureAnonymousAccount anonymous,
        TimeProvider timeProvider)
    {
        _locks = locks;
        _access = access;
        _db = db;
        _anonymous = anonymous;
        _timeProvider = timeProvider;
    }

    public Task<ComplaintActionResult> ExecuteAsync(
        long complaintId,
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        return CitizenComplaintTransition.ExecuteAsync(
            _locks,
            _access,
            _db,
            _anonymous,
            _timeProvider,
            complaintId,
            userId,
            role,
            async (complaint, ct) =>
            {
                _ = ComplaintStateMachine.Require(ComplaintAction.Confirm, complaint.Status);

                var hasRepair = await _db.ComplaintEvidence
                    .AnyAsync(
                        e => e.ComplaintId == complaint.Id && e.Purpose == EvidencePurpose.Repair,
                        ct);
                if (!hasRepair)
                {
                    throw new ConflictException(ErrorCodes.RepairEvidenceRequired);
                }
            },
            (complaint, now) => (complaint.Confirm(now), null),
            deleted: null,
            cancellationToken: cancellationToken);
    }
}
