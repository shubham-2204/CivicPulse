using CivicPulse.Application.Access;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Application.Complaints;

/// <summary>
/// Shared citizen lock, ownership and anonymous-actor steps for confirm, reopen,
/// soft-delete and restore.
/// </summary>
internal static class CitizenComplaintTransition
{
    public static Task<ComplaintActionResult> ExecuteAsync(
        ComplaintLockService locks,
        ComplaintAccessPolicy access,
        IApplicationDbContext db,
        EnsureAnonymousAccount anonymous,
        TimeProvider timeProvider,
        long complaintId,
        long userId,
        UserRole role,
        Func<Complaint, CancellationToken, Task> prepare,
        Func<Complaint, DateTime, (ComplaintTransition Transition, string? Note)> apply,
        bool? deleted,
        bool requireDeleted = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(locks);
        ArgumentNullException.ThrowIfNull(access);
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(anonymous);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(prepare);
        ArgumentNullException.ThrowIfNull(apply);

        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return locks.ExecuteAsync(
            complaintId,
            async (complaint, ct) =>
            {
                if (!access.IsOwner(userId, role, complaint))
                {
                    throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
                }

                await prepare(complaint, ct);
                var now = timeProvider.GetUtcNow().UtcDateTime;
                var (transition, note) = apply(complaint, now);
                var actorId = complaint.Anonymous
                    ? (await anonymous.ExecuteAsync(ct)).Id
                    : userId;
                db.ComplaintEvents.Add(
                    ComplaintEventWriter.Create(
                        complaint.Id,
                        transition,
                        actorId,
                        now,
                        userNote: note,
                        anonymous: complaint.Anonymous));

                return new ComplaintActionResult(
                    complaint.Id,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    complaint.UpdatedAt,
                    Deleted: deleted);
            },
            requireDeleted: requireDeleted,
            cancellationToken: cancellationToken);
    }
}
