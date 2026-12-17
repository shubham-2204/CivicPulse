using CivicPulse.Application.Accounts;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Accounts;

[Collection("civicpulse-db")]
public sealed class EnsureAnonymousAccountTests
{
    private readonly DatabaseFixture _fixture;

    public EnsureAnonymousAccountTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-109")]
    [Trait("Req", "VC-24")]
    public async Task Parallel_ensure_creates_one_account()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);

        var tasks = Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
        {
            await using var provider = CreateProvider();
            await using var scope = provider.CreateAsyncScope();
            var ensure = scope.ServiceProvider.GetRequiredService<EnsureAnonymousAccount>();
            return await ensure.ExecuteAsync(TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken));

        var users = await Task.WhenAll(tasks);
        Assert.True(users.All(u => u.Id > 0));
        Assert.True(users.Select(u => u.Id).Distinct().Count() == 1);

        await using var check = CreateProvider();
        await using var checkScope = check.CreateAsyncScope();
        var db = checkScope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var count = await db.Users.CountAsync(
            u => u.Email == AnonymousAccount.Email,
            TestContext.Current.CancellationToken);
        Assert.Equal(1, count);

        var row = await db.Users.SingleAsync(
            u => u.Email == AnonymousAccount.Email,
            TestContext.Current.CancellationToken);
        Assert.False(row.Enabled);
        Assert.Equal(AnonymousAccount.UnusablePasswordHash, row.PasswordHash);
        Assert.Equal(AnonymousAccount.DisplayName, row.DisplayName);
    }

    private ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCivicPulsePersistence(_fixture.ConnectionString);
        services.AddSingleton<TimeProvider>(_fixture.TimeProvider);
        services.AddScoped<EnsureAnonymousAccount>();
        return services.BuildServiceProvider();
    }
}
