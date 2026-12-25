using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Application.Complaints;

/// <summary>Administrator reject of a reported complaint.</summary>
public sealed class RejectComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public RejectComplaint(
        ComplaintLockService locks,
        IApplicationDbContext db,
        TimeProvider timeProvider)
    {
        _locks = locks;
        _db = db;
        _timeProvider = timeProvider;
    }

    public Task<ComplaintActionResult> ExecuteAsync(
        long complaintId,
        long actorUserId,
        UserRole role,
        string? note,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Administrator)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _locks.ExecuteAsync(
            complaintId,
            (complaint, cancellationToken) =>
            {
                _ = cancellationToken;
                ComplaintStateMachine.Require(ComplaintAction.Reject, complaint.Status);

                if (!NoteRules.TryNormalize(note, out var trimmed))
                {
                    throw new ValidationException(ErrorCodes.NoteRequiredReason);
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var transition = complaint.Reject(now);
                _db.ComplaintEvents.Add(
                    ComplaintEventWriter.Create(
                        complaint.Id,
                        transition,
                        actorUserId,
                        now,
                        userNote: trimmed));

                return Task.FromResult(
                    new ComplaintActionResult(
                        complaint.Id,
                        ComplaintStatusLiteral.ToLiteral(complaint.Status),
                        complaint.UpdatedAt));
            },
            cancellationToken: cancellationToken);
    }
}
