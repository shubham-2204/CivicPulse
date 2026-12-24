using CivicPulse.Application.Access;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-30 confirm (T-08).</summary>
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
        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _locks.ExecuteAsync(
            complaintId,
            async (complaint, ct) =>
            {
                if (!_access.IsOwner(userId, role, complaint))
                {
                    throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
                }

                _ = ComplaintStateMachine.Require(ComplaintAction.Confirm, complaint.Status);

                var hasRepair = await _db.ComplaintEvidence
                    .AnyAsync(
                        e => e.ComplaintId == complaint.Id && e.Purpose == EvidencePurpose.Repair,
                        ct);
                if (!hasRepair)
                {
                    throw new ConflictException(ErrorCodes.RepairEvidenceRequired);
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var transition = complaint.Confirm(now);
                var actorId = complaint.Anonymous
                    ? (await _anonymous.ExecuteAsync(ct)).Id
                    : userId;
                _db.ComplaintEvents.Add(
                    ComplaintEventWriter.Create(complaint.Id, transition, actorId, now, anonymous: complaint.Anonymous));

                return new ComplaintActionResult(
                    complaint.Id,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    complaint.UpdatedAt);
            },
            cancellationToken: cancellationToken);
    }
}

/// <summary>API-31 reopen (T-09).</summary>
public sealed class ReopenComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly ComplaintAccessPolicy _access;
    private readonly IApplicationDbContext _db;
    private readonly EnsureAnonymousAccount _anonymous;
    private readonly TimeProvider _timeProvider;

    public ReopenComplaint(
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
        string? note,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _locks.ExecuteAsync(
            complaintId,
            async (complaint, ct) =>
            {
                if (!_access.IsOwner(userId, role, complaint))
                {
                    throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
                }

                _ = ComplaintStateMachine.Require(ComplaintAction.Reopen, complaint.Status);

                if (!NoteRules.TryNormalize(note, out var trimmed))
                {
                    throw new ValidationException(ErrorCodes.NoteRequiredUpdate);
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var transition = complaint.Reopen(now);
                var actorId = complaint.Anonymous
                    ? (await _anonymous.ExecuteAsync(ct)).Id
                    : userId;
                _db.ComplaintEvents.Add(
                    ComplaintEventWriter.Create(
                        complaint.Id,
                        transition,
                        actorId,
                        now,
                        userNote: trimmed,
                        anonymous: complaint.Anonymous));

                return new ComplaintActionResult(
                    complaint.Id,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    complaint.UpdatedAt);
            },
            cancellationToken: cancellationToken);
    }
}

/// <summary>API-32 soft delete (T-10).</summary>
public sealed class SoftDeleteComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly ComplaintAccessPolicy _access;
    private readonly IApplicationDbContext _db;
    private readonly EnsureAnonymousAccount _anonymous;
    private readonly TimeProvider _timeProvider;

    public SoftDeleteComplaint(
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
        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _locks.ExecuteAsync(
            complaintId,
            async (complaint, ct) =>
            {
                if (!_access.IsOwner(userId, role, complaint))
                {
                    throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var transition = complaint.SoftDelete(now);
                var actorId = complaint.Anonymous
                    ? (await _anonymous.ExecuteAsync(ct)).Id
                    : userId;
                _db.ComplaintEvents.Add(
                    ComplaintEventWriter.Create(complaint.Id, transition, actorId, now, anonymous: complaint.Anonymous));

                return new ComplaintActionResult(
                    complaint.Id,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    complaint.UpdatedAt,
                    Deleted: true);
            },
            cancellationToken: cancellationToken);
    }
}

/// <summary>API-33 restore (T-11).</summary>
public sealed class RestoreComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly ComplaintAccessPolicy _access;
    private readonly IApplicationDbContext _db;
    private readonly EnsureAnonymousAccount _anonymous;
    private readonly TimeProvider _timeProvider;

    public RestoreComplaint(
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
        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _locks.ExecuteAsync(
            complaintId,
            async (complaint, ct) =>
            {
                // requireDeleted:true already enforced missing/not-deleted → 404
                if (!_access.IsOwner(userId, role, complaint))
                {
                    throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var transition = complaint.Restore(now);
                var actorId = complaint.Anonymous
                    ? (await _anonymous.ExecuteAsync(ct)).Id
                    : userId;
                _db.ComplaintEvents.Add(
                    ComplaintEventWriter.Create(complaint.Id, transition, actorId, now, anonymous: complaint.Anonymous));

                return new ComplaintActionResult(
                    complaint.Id,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    complaint.UpdatedAt,
                    Deleted: false);
            },
            requireDeleted: true,
            cancellationToken: cancellationToken);
    }
}
