using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>
/// Opens READ COMMITTED work, locks the complaint row FOR UPDATE, re-reads, then runs the change (TRD §14.2).
/// Lock order: complaint then officer (caller takes officer FOR SHARE when needed).
/// </summary>
public sealed class ComplaintLockService
{
    private readonly IApplicationDbContext _db;
    private readonly ITransactionRunner _transactions;
    private readonly IComplaintRowLock _locks;

    public ComplaintLockService(
        IApplicationDbContext db,
        ITransactionRunner transactions,
        IComplaintRowLock locks)
    {
        _db = db;
        _transactions = transactions;
        _locks = locks;
    }

    public Task ExecuteAsync(
        long complaintId,
        Func<Complaint, CancellationToken, Task> action,
        bool requireDeleted = false,
        CancellationToken cancellationToken = default)
    {
        return _transactions.RunAsync(
            ct => RunLockedAsync(complaintId, requireDeleted, action, ct),
            cancellationToken);
    }

    public Task<TResult> ExecuteAsync<TResult>(
        long complaintId,
        Func<Complaint, CancellationToken, Task<TResult>> action,
        bool requireDeleted = false,
        CancellationToken cancellationToken = default)
    {
        return _transactions.RunAsync(
            async ct =>
            {
                TResult? captured = default;
                await RunLockedAsync(
                    complaintId,
                    requireDeleted,
                    async (complaint, innerCt) =>
                    {
                        captured = await action(complaint, innerCt);
                    },
                    ct);
                return captured!;
            },
            cancellationToken);
    }

    private async Task RunLockedAsync(
        long complaintId,
        bool requireDeleted,
        Func<Complaint, CancellationToken, Task> action,
        CancellationToken cancellationToken)
    {
        await _locks.LockComplaintForUpdateAsync(complaintId, cancellationToken);

        var complaint = await _db.Complaints
            .SingleOrDefaultAsync(c => c.Id == complaintId, cancellationToken);

        if (complaint is null)
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        if (requireDeleted)
        {
            if (complaint.DeletedAt is null)
            {
                throw new NotFoundException(ErrorCodes.ReportNotFound);
            }
        }
        else if (complaint.DeletedAt is not null)
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        await action(complaint, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
