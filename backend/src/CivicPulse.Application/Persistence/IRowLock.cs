namespace CivicPulse.Application.Persistence;

/// <summary>
/// Parameterised <c>SELECT id … FOR UPDATE</c> / <c>FOR SHARE</c> on the EF connection (TRD §14.2–§14.3).
/// Must run inside an open <see cref="ITransactionRunner"/> transaction.
/// </summary>
public interface IRowLock
{
    Task LockComplaintForUpdateAsync(long complaintId, CancellationToken cancellationToken = default);

    Task LockComplaintForShareAsync(long complaintId, CancellationToken cancellationToken = default);

    Task<bool> TryLockUserForUpdateAsync(long userId, CancellationToken cancellationToken = default);

    Task<bool> TryLockUserForShareAsync(long userId, CancellationToken cancellationToken = default);
}
