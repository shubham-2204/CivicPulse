using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Persistence;

[Collection("civicpulse-db")]
public sealed class MigrationTests
{
    private readonly DatabaseFixture _fixture;

    public MigrationTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-059")]
    [Trait("Req", "IMP-060")]
    [Trait("Req", "IMP-061")]
    [Trait("Req", "VC-08")]
    public async Task Initial_migration_applies_seed_and_second_migrate_is_noop()
    {
        await using var provider = _fixture.CreateMigrationProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var cancellation = TestContext.Current.CancellationToken;

        // Destructive empty-schema proof: drop then migrate, then restore fixture baseline.
        await MigrationHarness.ResetSchemaAsync(db, cancellation);
        Assert.Empty(await db.Database.GetAppliedMigrationsAsync(cancellation));

        await MigrationHarness.ApplyInitialMigrationAsync(db, cancellation);

        var applied = (await db.Database.GetAppliedMigrationsAsync(cancellation)).ToArray();
        Assert.Single(applied);
        Assert.Contains("InitialCreate", applied[0], StringComparison.Ordinal);

        Assert.Equal(9, await db.Departments.AsNoTracking().CountAsync(cancellation));
        Assert.Equal(16, await db.Categories.AsNoTracking().CountAsync(cancellation));
        Assert.Equal(
            168,
            await db.Categories.AsNoTracking()
                .Where(category => category.Code == "ROADS")
                .Select(category => category.TargetHours)
                .SingleAsync(cancellation));
        Assert.Equal(
            12,
            await db.Categories.AsNoTracking()
                .Where(category => category.Code == "DEAD_ANIMAL_REMOVAL")
                .Select(category => category.TargetHours)
                .SingleAsync(cancellation));

        await MigrationHarness.ApplyUpgradeWithExistingRowsAsync(db, cancellation);

        Assert.Empty(await db.Database.GetPendingMigrationsAsync(cancellation));
        Assert.Equal(9, await db.Departments.AsNoTracking().CountAsync(cancellation));
        Assert.Equal(16, await db.Categories.AsNoTracking().CountAsync(cancellation));
        Assert.Equal(
            applied,
            (await db.Database.GetAppliedMigrationsAsync(cancellation)).ToArray());
    }

    [Fact]
    [Trait("Req", "IMP-060")]
    public async Task Startup_migration_skips_testing_environment()
    {
        await using var provider = _fixture.CreateProvider();
        await StartupMigration.ApplyAsync(provider, "Testing", TestContext.Current.CancellationToken);
    }

    [Fact]
    [Trait("Req", "IMP-060")]
    [Trait("Req", "DBO-06")]
    public async Task Startup_migration_applies_using_migration_connection_on_non_testing_environment()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _fixture.ConnectionString,
                ["ConnectionStrings:Migration"] = _fixture.MigrationConnectionString,
            })
            .Build();

        await using var provider = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddLogging()
            .AddCivicPulsePersistence()
            .BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var cancellation = TestContext.Current.CancellationToken;

        await StartupMigration.ApplyAsync(provider, "Development", cancellation);

        Assert.Equal(9, await db.Departments.AsNoTracking().CountAsync(cancellation));
        Assert.Equal(16, await db.Categories.AsNoTracking().CountAsync(cancellation));

        // When ConnectionStrings:Migration is absent and schema is already up to date, runtime succeeds without DDL.
        await using var runtimeOnlyProvider = _fixture.CreateProvider();
        await StartupMigration.ApplyAsync(runtimeOnlyProvider, "Development", cancellation);
    }

    [Fact]
    [Trait("Req", "IMP-060")]
    [Trait("Req", "DBO-06")]
    public async Task Startup_migration_failure_names_connection_setting_only()
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddCivicPulsePersistence(
                "Server=127.0.0.1;Port=1;Database=civicpulse_test;User ID=nobody;Password=wrong;CharSet=utf8mb4")
            .BuildServiceProvider();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => StartupMigration.ApplyAsync(provider, "Development", TestContext.Current.CancellationToken));

        Assert.Contains("ConnectionStrings:Default", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Password", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("wrong", exception.Message, StringComparison.Ordinal);
    }
}
