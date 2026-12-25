using CivicPulse.Application.Access;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Application.Complaints;

/// <summary>Citizen reopen of a resolved complaint.</summary>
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
        string? trimmed = null;
        return CitizenComplaintTransition.ExecuteAsync(
            _locks,
            _access,
            _db,
            _anonymous,
            _timeProvider,
            complaintId,
            userId,
            role,
            (complaint, ct) =>
            {
                _ = ct;
                _ = ComplaintStateMachine.Require(ComplaintAction.Reopen, complaint.Status);

                if (!NoteRules.TryNormalize(note, out trimmed))
                {
                    throw new ValidationException(ErrorCodes.NoteRequiredUpdate);
                }

                return Task.CompletedTask;
            },
            (complaint, now) => (complaint.Reopen(now), trimmed),
            deleted: null,
            cancellationToken: cancellationToken);
    }
}
