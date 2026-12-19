using System.Data;
using CivicPulse.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="ITransactionRunner"/> (TRD §13.8, §14.3).</summary>
public sealed class EfTransactionRunner : ITransactionRunner
{
    private readonly CivicPulseDbContext _db;

    public EfTransactionRunner(CivicPulseDbContext db)
    {
        _db = db;
    }

    public Task RunAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        return RunCoreAsync(
            async ct =>
            {
                await action(ct);
                return true;
            },
            cancellationToken);
    }

    public Task<TResult> RunAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        return RunCoreAsync(action, cancellationToken);
    }

    private async Task<TResult> RunCoreAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken)
    {
        Exception? lastDeadlock = null;

        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                await using var transaction = await _db.Database
                    .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
                var result = await action(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception exception) when (attempt == 0 && MySqlErrorNumbers.IsDeadlock(exception))
            {
                lastDeadlock = exception;
                _db.ChangeTracker.Clear();
            }
            catch
            {
                _db.ChangeTracker.Clear();
                throw;
            }
        }

        throw lastDeadlock
            ?? new InvalidOperationException("Transaction retry exhausted without a deadlock exception.");
    }
}
