namespace CivicPulse.Application.Persistence;

/// <summary>
/// Parameterised <c>SELECT id … FOR UPDATE</c> / <c>FOR SHARE</c> on the EF connection (TRD §14.2–§14.3).
/// Must run inside an open <see cref="ITransactionRunner"/> transaction.
/// </summary>
public interface IComplaintRowLock
{
    Task LockComplaintForUpdateAsync(long complaintId, CancellationToken cancellationToken = default);

    Task LockComplaintForShareAsync(long complaintId, CancellationToken cancellationToken = default);

    Task LockUserForUpdateAsync(long userId, CancellationToken cancellationToken = default);

    Task LockUserForShareAsync(long userId, CancellationToken cancellationToken = default);
}
