using CivicPulse.Application.Access;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using CivicPulse.Domain.Entities;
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

    public SupportComplaint(
        IApplicationDbContext db,
        ITransactionRunner transactions,
        IComplaintRowLock locks,
        ComplaintAccessPolicy access,
        TimeProvider timeProvider)
    {
        _db = db;
        _transactions = transactions;
        _locks = locks;
        _access = access;
        _timeProvider = timeProvider;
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
                _db.ComplaintSupports.Add(ComplaintSupport.Create(complaint.Id, userId, now));
                try
                {
                    await _db.SaveChangesAsync(ct);
                }
                catch (DbUpdateException exception) when (LooksLikeDuplicateKey(exception))
                {
                    // Idempotent success (VC-22).
                }

                var count = await _db.ComplaintSupports.AsNoTracking()
                    .CountAsync(s => s.ComplaintId == complaint.Id, ct);
                return new SupportComplaintResult(true, count);
            },
            cancellationToken);
    }

    private static bool LooksLikeDuplicateKey(DbUpdateException exception)
    {
        for (var current = (Exception?)exception; current is not null; current = current.InnerException)
        {
            var text = current.Message;
            if (text.Contains("1062", StringComparison.Ordinal)
                || text.Contains("Duplicate", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

public sealed record SupportComplaintResult(bool Supported, int SupporterCount);
