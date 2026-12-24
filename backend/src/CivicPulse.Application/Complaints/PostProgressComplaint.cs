using CivicPulse.Application.Access;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Application.Complaints;

/// <summary>API-28 progress update (T-06; TRD §9.9, §14.2, §14.4).</summary>
public sealed class PostProgressComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public PostProgressComplaint(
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
        if (role != UserRole.Officer)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _locks.ExecuteAsync(
            complaintId,
            (complaint, cancellationToken) =>
            {
                _ = cancellationToken;
                if (!ComplaintAccessPolicy.IsAssignedOfficer(actorUserId, role, complaint))
                {
                    throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
                }

                _ = ComplaintStateMachine.Require(ComplaintAction.PostProgress, complaint.Status);

                if (!NoteRules.TryNormalize(note, out var trimmed))
                {
                    throw new ValidationException(ErrorCodes.NoteRequiredUpdate);
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var transition = complaint.PostProgress(now);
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
