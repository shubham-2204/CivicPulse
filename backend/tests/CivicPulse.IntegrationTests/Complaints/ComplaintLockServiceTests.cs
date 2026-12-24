using System.Collections.Concurrent;
using CivicPulse.Application.Complaints;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Complaints;

[Collection("civicpulse-db")]
public sealed class ComplaintLockServiceTests
{
    private readonly DatabaseFixture _fixture;

    public ComplaintLockServiceTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-103")]
    public async Task Two_lock_service_actions_serialize_on_one_complaint()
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
                connection, "lock-svc@example.com", TestContext.Current.CancellationToken);
            complaintId = await SqlTestData.InsertComplaintAsync(
                connection,
                citizen,
                "CP-2026-LOCKSVC0001",
                cancellationToken: TestContext.Current.CancellationToken);
        }

        var order = new ConcurrentQueue<string>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = Task.Run(async () =>
        {
            await using var provider = CreateProviderWithLockService();
            await using var scope = provider.CreateAsyncScope();
            var locks = scope.ServiceProvider.GetRequiredService<ComplaintLockService>();
            await locks.ExecuteAsync(complaintId, async (_, ct) =>
            {
                order.Enqueue("a-locked");
                gate.SetResult();
                await Task.Delay(350, ct);
                order.Enqueue("a-done");
            }, cancellationToken: TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken);

        await gate.Task.WaitAsync(TestContext.Current.CancellationToken);

        var second = Task.Run(async () =>
        {
            await using var provider = CreateProviderWithLockService();
            await using var scope = provider.CreateAsyncScope();
            var locks = scope.ServiceProvider.GetRequiredService<ComplaintLockService>();
            order.Enqueue("b-waiting");
            await locks.ExecuteAsync(complaintId, (_, _) =>
            {
                order.Enqueue("b-locked");
                return Task.CompletedTask;
            }, cancellationToken: TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken);

        await Task.WhenAll(first, second);
        var sequence = order.ToArray();
        Assert.Equal(["a-locked", "b-waiting", "a-done", "b-locked"], sequence);
    }

    [Fact]
    [Trait("Req", "IMP-103")]
    public async Task Deleted_complaint_is_not_found_unless_restore_path()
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
                connection, "lock-del@example.com", TestContext.Current.CancellationToken);
            complaintId = await SqlTestData.InsertComplaintAsync(
                connection,
                citizen,
                "CP-2026-LOCKDEL0001",
                cancellationToken: TestContext.Current.CancellationToken);
        }

        await using (var provider = CreateProviderWithLockService())
        await using (var scope = provider.CreateAsyncScope())
        {
            var locks = scope.ServiceProvider.GetRequiredService<ComplaintLockService>();
            await locks.ExecuteAsync(complaintId, (complaint, _) =>
            {
                complaint.SoftDelete(DateTime.UtcNow);
                return Task.CompletedTask;
            }, cancellationToken: TestContext.Current.CancellationToken);
        }

        await using (var provider = CreateProviderWithLockService())
        await using (var scope = provider.CreateAsyncScope())
        {
            var locks = scope.ServiceProvider.GetRequiredService<ComplaintLockService>();
            await Assert.ThrowsAsync<NotFoundException>(() =>
                locks.ExecuteAsync(
                    complaintId,
                    (_, _) => Task.CompletedTask,
                    cancellationToken: TestContext.Current.CancellationToken));

            await locks.ExecuteAsync(
                complaintId,
                (complaint, _) =>
                {
                    complaint.Restore(DateTime.UtcNow);
                    return Task.CompletedTask;
                },
                requireDeleted: true,
                cancellationToken: TestContext.Current.CancellationToken);
        }
    }

    private ServiceProvider CreateProviderWithLockService()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCivicPulsePersistence(_fixture.ConnectionString);
        services.AddScoped<ComplaintLockService>();
        return services.BuildServiceProvider();
    }
}
