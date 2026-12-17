namespace CivicPulse.Application.Persistence;

/// <summary>
/// Runs a writing use case inside one explicit READ COMMITTED transaction (TRD §13.8, §14.3).
/// Retries once on MySQL deadlock 1213 after <c>ChangeTracker.Clear()</c>.
/// </summary>
public interface ITransactionRunner
{
    Task RunAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);

    Task<TResult> RunAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default);
}
