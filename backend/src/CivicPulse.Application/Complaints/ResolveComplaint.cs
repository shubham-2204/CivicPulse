using CivicPulse.Application.Access;
using CivicPulse.Application.Evidence;
using CivicPulse.Application.Imaging;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;
using Microsoft.EntityFrameworkCore;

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

    public async Task<ComplaintActionResult> ExecuteAsync(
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

        var preview = await _db.Complaints.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == complaintId, cancellationToken);
        _ = EnsureCanResolve(preview, actorUserId, role, note);

        // Sanitise before the row lock so CPU work does not hold FOR UPDATE (AUD-12).
        var sanitized = await _sanitizer.SanitizeAsync(photoBytes, cancellationToken);

        return await _locks.ExecuteAsync(
            complaintId,
            async (complaint, ct) =>
            {
                var lockedNote = EnsureCanResolve(complaint, actorUserId, role, note);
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
                        userNote: lockedNote));

                return new ComplaintActionResult(
                    complaint.Id,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    complaint.UpdatedAt);
            },
            cancellationToken: cancellationToken);
    }

    private static string EnsureCanResolve(
        Complaint? complaint,
        long actorUserId,
        UserRole role,
        string? note)
    {
        if (!ComplaintAccessPolicy.Exists(complaint))
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        if (!ComplaintAccessPolicy.IsAssignedOfficer(actorUserId, role, complaint!))
        {
            throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
        }

        _ = ComplaintStateMachine.Require(ComplaintAction.Resolve, complaint!.Status);

        if (!NoteRules.TryNormalize(note, out var trimmed))
        {
            throw new ValidationException(ErrorCodes.NoteRequiredUpdate);
        }

        return trimmed;
    }
}
