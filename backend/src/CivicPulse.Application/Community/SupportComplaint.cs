using CivicPulse.Application.Access;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Community;

/// <summary>API-37 community support (TRD §9.10, §18.4, TA-04).</summary>
public sealed class SupportComplaint
{
    private readonly IApplicationDbContext _db;
    private readonly ITransactionRunner _transactions;
    private readonly IComplaintRowLock _locks;
    private readonly ComplaintAccessPolicy _access;
    private readonly TimeProvider _timeProvider;
    private readonly IDatabaseErrorClassifier _errorClassifier;

    public SupportComplaint(
        IApplicationDbContext db,
        ITransactionRunner transactions,
        IComplaintRowLock locks,
        ComplaintAccessPolicy access,
        TimeProvider timeProvider,
        IDatabaseErrorClassifier errorClassifier)
    {
        _db = db;
        _transactions = transactions;
        _locks = locks;
        _access = access;
        _timeProvider = timeProvider;
        _errorClassifier = errorClassifier;
    }

    public Task<SupportComplaintResult> ExecuteAsync(
        long complaintId,
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        return _transactions.RunAsync(
            async ct =>
            {
                await _locks.LockComplaintForShareAsync(complaintId, ct);
                var complaint = await _db.Complaints
                    .SingleOrDefaultAsync(c => c.Id == complaintId, ct);

                if (!ComplaintAccessPolicy.Exists(complaint))
                {
                    throw new NotFoundException(ErrorCodes.ReportNotFound);
                }

                if (_access.IsOwner(userId, role, complaint!))
                {
                    throw new ValidationException(ErrorCodes.SupportOwn);
                }

                if (complaint!.Status is ComplaintStatus.Closed or ComplaintStatus.Rejected)
                {
                    throw new ConflictException(ErrorCodes.SupportInactive);
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var support = ComplaintSupport.Create(complaint.Id, userId, now);
                _db.ComplaintSupports.Add(support);
                try
                {
                    await _db.SaveChangesAsync(ct);
                }
                catch (DbUpdateException exception)
                    when (_errorClassifier.IsUniqueConstraintViolation(exception, UniqueConstraints.ComplaintSupportKey))
                {
                    // Idempotent success (VC-22); the failed insert must not be retried by a later save.
                    _db.ComplaintSupports.Entry(support).State = EntityState.Detached;
                }

                var count = await _db.ComplaintSupports.AsNoTracking()
                    .CountAsync(s => s.ComplaintId == complaint.Id, ct);
                return new SupportComplaintResult(true, count);
            },
            cancellationToken);
    }
}

public sealed record SupportComplaintResult(bool Supported, int SupporterCount);
