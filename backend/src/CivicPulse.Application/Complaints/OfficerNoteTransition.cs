using CivicPulse.Application.Access;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Application.Complaints;

/// <summary>
/// Shared assigned-officer note transition for start-work and progress updates.
/// The caller supplies the action and the entity method that applies it.
/// </summary>
internal static class OfficerNoteTransition
{
    public static Task<ComplaintActionResult> ExecuteAsync(
        ComplaintLockService locks,
        IApplicationDbContext db,
        TimeProvider timeProvider,
        long complaintId,
        long actorUserId,
        UserRole role,
        string? note,
        ComplaintAction action,
        Func<Complaint, DateTime, ComplaintTransition> apply,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(locks);
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(apply);

        if (role != UserRole.Officer)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return locks.ExecuteAsync(
            complaintId,
            (complaint, cancellationToken) =>
            {
                _ = cancellationToken;
                if (!ComplaintAccessPolicy.IsAssignedOfficer(actorUserId, role, complaint))
                {
                    throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
                }

                _ = ComplaintStateMachine.Require(action, complaint.Status);

                if (!NoteRules.TryNormalize(note, out var trimmed))
                {
                    throw new ValidationException(ErrorCodes.NoteRequiredUpdate);
                }

                var now = timeProvider.GetUtcNow().UtcDateTime;
                var transition = apply(complaint, now);
                db.ComplaintEvents.Add(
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
