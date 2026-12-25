using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Administration;

/// <summary>Enable or disable an officer and write the administration event.</summary>
public sealed class SetOfficerEnabled
{
    private static readonly ComplaintStatus[] _activeWorkStatuses =
    [
        ComplaintStatus.Assigned,
        ComplaintStatus.InProgress,
        ComplaintStatus.Resolved,
    ];

    private readonly IApplicationDbContext _db;
    private readonly ITransactionRunner _transactions;
    private readonly IRowLock _rowLocks;
    private readonly TimeProvider _timeProvider;

    public SetOfficerEnabled(
        IApplicationDbContext db,
        ITransactionRunner transactions,
        IRowLock rowLocks,
        TimeProvider timeProvider)
    {
        _db = db;
        _transactions = transactions;
        _rowLocks = rowLocks;
        _timeProvider = timeProvider;
    }

    public Task<OfficerListItem> EnableAsync(
        long officerId,
        long actorUserId,
        UserRole role,
        CancellationToken cancellationToken = default)
        => ExecuteAsync(officerId, actorUserId, role, enable: true, cancellationToken);

    public Task<OfficerListItem> DisableAsync(
        long officerId,
        long actorUserId,
        UserRole role,
        CancellationToken cancellationToken = default)
        => ExecuteAsync(officerId, actorUserId, role, enable: false, cancellationToken);

    private Task<OfficerListItem> ExecuteAsync(
        long officerId,
        long actorUserId,
        UserRole role,
        bool enable,
        CancellationToken cancellationToken)
    {
        if (role != UserRole.Administrator)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _transactions.RunAsync(
            async ct =>
            {
                if (!await _rowLocks.TryLockUserForUpdateAsync(officerId, ct))
                {
                    throw new ValidationException(ErrorCodes.OfficerUnknown);
                }

                var officer = await _db.Users.SingleOrDefaultAsync(u => u.Id == officerId, ct);
                if (officer is null || officer.Role != UserRole.Officer)
                {
                    throw new ValidationException(ErrorCodes.OfficerUnknown);
                }

                if (!enable)
                {
                    var hasActiveWork = await _db.Complaints.AsNoTracking()
                        .AnyAsync(
                            c => c.AssignedOfficerId == officerId
                                 && c.DeletedAt == null
                                 && _activeWorkStatuses.Contains(c.Status),
                            ct);
                    if (hasActiveWork)
                    {
                        throw new ConflictException(ErrorCodes.OfficerHasActiveWork);
                    }
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                officer.SetEnabled(enable, now);
                _db.AdministrationEvents.Add(
                    AdministrationEvent.Create(
                        enable
                            ? AdministrationEventCode.OfficerEnabled
                            : AdministrationEventCode.OfficerDisabled,
                        actorUserId,
                        officer.Id,
                        now));
                await _db.SaveChangesAsync(ct);

                var department = await _db.Departments.AsNoTracking()
                    .SingleAsync(d => d.Id == officer.DepartmentId, ct);
                return ListOfficers.ToItem(
                    officer,
                    new Dictionary<long, Department> { [department.Id] = department });
            },
            cancellationToken);
    }
}
