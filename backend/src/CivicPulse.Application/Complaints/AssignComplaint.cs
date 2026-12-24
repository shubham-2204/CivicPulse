using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-25 assign and reassign (T-02, T-03; TRD §9.9, §14.2–§14.3).</summary>
public sealed class AssignComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly IRowLock _rowLocks;
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public AssignComplaint(
        ComplaintLockService locks,
        IRowLock rowLocks,
        IApplicationDbContext db,
        TimeProvider timeProvider)
    {
        _locks = locks;
        _rowLocks = rowLocks;
        _db = db;
        _timeProvider = timeProvider;
    }

    public Task<ComplaintActionResult> ExecuteAsync(
        long complaintId,
        long actorUserId,
        UserRole role,
        long? departmentId,
        long? officerId,
        string? note,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Administrator)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _locks.ExecuteAsync(
            complaintId,
            async (complaint, ct) =>
            {
                var action = complaint.Status == ComplaintStatus.Assigned
                    ? ComplaintAction.Reassign
                    : ComplaintAction.Assign;
                _ = ComplaintStateMachine.Require(action, complaint.Status);

                if (departmentId is not long deptId)
                {
                    throw new ValidationException(ErrorCodes.DepartmentInvalid);
                }

                var department = await _db.Departments
                    .AsNoTracking()
                    .SingleOrDefaultAsync(d => d.Id == deptId, ct);
                if (department is null || !department.Enabled)
                {
                    throw new ValidationException(ErrorCodes.DepartmentInvalid);
                }

                if (officerId is not long oid)
                {
                    throw new ValidationException(ErrorCodes.OfficerUnknown);
                }

                if (!await _rowLocks.TryLockUserForShareAsync(oid, ct))
                {
                    throw new ValidationException(ErrorCodes.OfficerUnknown);
                }

                var officer = await _db.Users.SingleOrDefaultAsync(u => u.Id == oid, ct);
                if (officer is null || officer.Role != UserRole.Officer)
                {
                    throw new ValidationException(ErrorCodes.OfficerUnknown);
                }

                if (!officer.Enabled || officer.DepartmentId != deptId)
                {
                    throw new ValidationException(ErrorCodes.OfficerInvalid);
                }

                if (!NoteRules.TryNormalize(note, out var trimmed))
                {
                    throw new ValidationException(ErrorCodes.NoteRequiredReason);
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var transition = complaint.Assign(deptId, oid, now);
                _db.ComplaintEvents.Add(
                    ComplaintEventWriter.Create(
                        complaint.Id,
                        transition,
                        actorUserId,
                        now,
                        userNote: trimmed,
                        subjectName: officer.DisplayName));

                return new ComplaintActionResult(
                    complaint.Id,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    complaint.UpdatedAt);
            },
            cancellationToken: cancellationToken);
    }
}
