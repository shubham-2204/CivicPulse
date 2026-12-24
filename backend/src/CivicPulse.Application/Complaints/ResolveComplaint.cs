using CivicPulse.Application.Access;
using CivicPulse.Application.Evidence;
using CivicPulse.Application.Imaging;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Application.Complaints;

/// <summary>API-29 resolve with repair evidence (T-07; TRD §9.9, §14.2, §15).</summary>
public sealed class ResolveComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly IApplicationDbContext _db;
    private readonly IImageSanitizer _sanitizer;
    private readonly EvidenceService _evidence;
    private readonly TimeProvider _timeProvider;

    public ResolveComplaint(
        ComplaintLockService locks,
        IApplicationDbContext db,
        IImageSanitizer sanitizer,
        EvidenceService evidence,
        TimeProvider timeProvider)
    {
        _locks = locks;
        _db = db;
        _sanitizer = sanitizer;
        _evidence = evidence;
        _timeProvider = timeProvider;
    }

    public Task<ComplaintActionResult> ExecuteAsync(
        long complaintId,
        long actorUserId,
        UserRole role,
        string? note,
        ReadOnlyMemory<byte> photoBytes,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Officer)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _locks.ExecuteAsync(
            complaintId,
            async (complaint, ct) =>
            {
                if (!ComplaintAccessPolicy.IsAssignedOfficer(actorUserId, role, complaint))
                {
                    throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
                }

                _ = ComplaintStateMachine.Require(ComplaintAction.Resolve, complaint.Status);

                if (!NoteRules.TryNormalize(note, out var trimmed))
                {
                    throw new ValidationException(ErrorCodes.NoteRequiredUpdate);
                }

                // Photograph after lock, assignment, status and note (TRD §14.2).
                var sanitized = await _sanitizer.SanitizeAsync(photoBytes, ct);
                await _evidence.AddSanitizedAsync(
                    complaint.Id,
                    EvidencePurpose.Repair,
                    sanitized,
                    ct);

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var transition = complaint.Resolve(now);
                _db.ComplaintEvents.Add(
                    ComplaintEventWriter.Create(
                        complaint.Id,
                        transition,
                        actorUserId,
                        now,
                        userNote: trimmed));

                return new ComplaintActionResult(
                    complaint.Id,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    complaint.UpdatedAt);
            },
            cancellationToken: cancellationToken);
    }
}
