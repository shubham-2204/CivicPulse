using System.Collections.Concurrent;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Persistence;

[Collection("civicpulse-db")]
public sealed class TransactionLockTests
{
    private readonly DatabaseFixture _fixture;

    public TransactionLockTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-062")]
    [Trait("Req", "VC-25")]
    public async Task Two_transactions_on_one_row_serialize()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var setup = _fixture.CreateProvider();
        long complaintId;
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            var connection = db.Database.GetDbConnection();
            var citizen = await SqlTestData.InsertCitizenAsync(
                connection, "lock-serial@example.com", TestContext.Current.CancellationToken);
            complaintId = await SqlTestData.InsertComplaintAsync(
                connection, citizen, "CP-2026-LOCKSERIAL01", cancellationToken: TestContext.Current.CancellationToken);
        }

        var order = new ConcurrentQueue<string>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = Task.Run(async () =>
        {
            await using var provider = _fixture.CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var runner = scope.ServiceProvider.GetRequiredService<ITransactionRunner>();
            var locks = scope.ServiceProvider.GetRequiredService<IComplaintRowLock>();
            await runner.RunAsync(async ct =>
            {
                await locks.LockComplaintForUpdateAsync(complaintId, ct);
                order.Enqueue("a-locked");
                gate.SetResult();
                await Task.Delay(400, ct);
                order.Enqueue("a-done");
            }, TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken);

        await gate.Task.WaitAsync(TestContext.Current.CancellationToken);

        var second = Task.Run(async () =>
        {
            await using var provider = _fixture.CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var runner = scope.ServiceProvider.GetRequiredService<ITransactionRunner>();
            var locks = scope.ServiceProvider.GetRequiredService<IComplaintRowLock>();
            await runner.RunAsync(async ct =>
            {
                order.Enqueue("b-waiting");
                await locks.LockComplaintForUpdateAsync(complaintId, ct);
                order.Enqueue("b-locked");
            }, TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken);

        await Task.WhenAll(first, second);
        var sequence = order.ToArray();
        Assert.Contains("a-locked", sequence);
        Assert.Contains("a-done", sequence);
        Assert.Contains("b-locked", sequence);
        Assert.True(
            Array.IndexOf(sequence, "a-done") < Array.IndexOf(sequence, "b-locked"),
            string.Join(",", sequence));
    }

    [Fact]
    [Trait("Req", "IMP-062")]
    public async Task Deadlock_is_retried_once_by_transaction_runner()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        long id1;
        long id2;
        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            var connection = db.Database.GetDbConnection();
            var citizen = await SqlTestData.InsertCitizenAsync(
                connection, "lock-dead@example.com", TestContext.Current.CancellationToken);
            id1 = await SqlTestData.InsertComplaintAsync(
                connection, citizen, "CP-2026-DEADLOCK0001", cancellationToken: TestContext.Current.CancellationToken);
            id2 = await SqlTestData.InsertComplaintAsync(
                connection, citizen, "CP-2026-DEADLOCK0002", cancellationToken: TestContext.Current.CancellationToken);
        }

        var attemptsA = 0;
        var attemptsB = 0;
        // Completions survive retries (unlike Barrier), so a retried attempt does not hang.
        var aHasFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var bHasFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var taskA = Task.Run(async () =>
        {
            await using var provider = _fixture.CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var runner = scope.ServiceProvider.GetRequiredService<ITransactionRunner>();
            var locks = scope.ServiceProvider.GetRequiredService<IComplaintRowLock>();
            await runner.RunAsync(async ct =>
            {
                Interlocked.Increment(ref attemptsA);
                await locks.LockComplaintForUpdateAsync(id1, ct);
                aHasFirst.TrySetResult();
                await bHasFirst.Task.WaitAsync(ct);
                await locks.LockComplaintForUpdateAsync(id2, ct);
            }, TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken);

        var taskB = Task.Run(async () =>
        {
            await using var provider = _fixture.CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var runner = scope.ServiceProvider.GetRequiredService<ITransactionRunner>();
            var locks = scope.ServiceProvider.GetRequiredService<IComplaintRowLock>();
            await runner.RunAsync(async ct =>
            {
                Interlocked.Increment(ref attemptsB);
                await locks.LockComplaintForUpdateAsync(id2, ct);
                bHasFirst.TrySetResult();
                await aHasFirst.Task.WaitAsync(ct);
                await locks.LockComplaintForUpdateAsync(id1, ct);
            }, TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken);

        await Task.WhenAll(taskA, taskB);
        Assert.True(attemptsA + attemptsB >= 3, $"attempts A={attemptsA} B={attemptsB}");
    }

    [Fact]
    [Trait("Req", "IMP-062")]
    public async Task Lock_wait_timeout_maps_to_service_unavailable()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        long complaintId;
        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            var connection = db.Database.GetDbConnection();
            var citizen = await SqlTestData.InsertCitizenAsync(
                connection, "lock-wait@example.com", TestContext.Current.CancellationToken);
            complaintId = await SqlTestData.InsertComplaintAsync(
                connection, citizen, "CP-2026-LOCKWAIT0001", cancellationToken: TestContext.Current.CancellationToken);
        }

        await using var holderProvider = _fixture.CreateProvider();
        await using var holderScope = holderProvider.CreateAsyncScope();
        var holderRunner = holderScope.ServiceProvider.GetRequiredService<ITransactionRunner>();
        var holderLocks = holderScope.ServiceProvider.GetRequiredService<IComplaintRowLock>();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        using var holdCts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var hold = holderRunner.RunAsync(async ct =>
        {
            await holderLocks.LockComplaintForUpdateAsync(complaintId, ct);
            release.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
        }, holdCts.Token);

        await release.Task.WaitAsync(TestContext.Current.CancellationToken);

        await using var waiterProvider = _fixture.CreateProvider();
        await using var waiterScope = waiterProvider.CreateAsyncScope();
        var waiterDb = waiterScope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await using var waiterTx = await waiterDb.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted,
            TestContext.Current.CancellationToken);
        await using (var setTimeout = waiterDb.Database.GetDbConnection().CreateCommand())
        {
            setTimeout.Transaction = waiterDb.Database.CurrentTransaction!.GetDbTransaction();
            setTimeout.CommandText = "SET innodb_lock_wait_timeout = 1";
            await setTimeout.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        var waiterLocks = waiterScope.ServiceProvider.GetRequiredService<IComplaintRowLock>();
        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            waiterLocks.LockComplaintForUpdateAsync(complaintId, TestContext.Current.CancellationToken));

        Assert.True(MySqlErrorNumbers.IsLockWaitTimeout(exception), exception.ToString());
        Assert.True(MySqlErrorNumbers.MapsToServiceUnavailable(exception));

        await holdCts.CancelAsync();
        try
        {
            await hold;
        }
        catch (OperationCanceledException)
        {
        }
    }

    [Fact]
    [Trait("Req", "IMP-062")]
    [Trait("Req", "S-11")]
    public async Task Duplicate_key_1062_is_recognised()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();
        await SqlTestData.InsertCitizenAsync(
            connection, "dup@example.com", TestContext.Current.CancellationToken);

        var exception = await Assert.ThrowsAnyAsync<Exception>(async () =>
            await SqlTestData.InsertCitizenAsync(
                connection, "dup@example.com", TestContext.Current.CancellationToken));

        Assert.True(MySqlErrorNumbers.IsDuplicateKey(exception), exception.ToString());
        Assert.True(MySqlErrorNumbers.TryGetNumber(exception, out var number));
        Assert.Equal(MySqlErrorNumbers.DuplicateKey, number);
    }

    [Fact]
    [Trait("Req", "IMP-062")]
    public async Task Missing_complaint_lock_throws_not_found()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<ITransactionRunner>();
        var locks = scope.ServiceProvider.GetRequiredService<IComplaintRowLock>();

        var exception = await Assert.ThrowsAsync<NotFoundException>(() =>
            runner.RunAsync(ct => locks.LockComplaintForUpdateAsync(9_999_999, ct), TestContext.Current.CancellationToken));

        Assert.Equal(ErrorCodes.ReportNotFound.Code, exception.ErrorCode);
    }
}
