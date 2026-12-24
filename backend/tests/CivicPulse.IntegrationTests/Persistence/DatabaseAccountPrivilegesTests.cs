using CivicPulse.Application.Security;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.Infrastructure.Security;
using CivicPulse.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Persistence;

[Collection("civicpulse-db")]
public sealed class DatabaseAccountPrivilegesTests
{
    private static readonly int[] _privilegeDeniedErrorNumbers = [1044, 1142, 1227];
    private readonly DatabaseFixture _fixture;

    public DatabaseAccountPrivilegesTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "DBO-06")]
    [Trait("Req", "IMP-003")]
    [Trait("Req", "IMP-060")]
    public async Task Runtime_and_migration_accounts_are_separate_and_enforce_least_privilege()
    {
        var ct = TestContext.Current.CancellationToken;
        var runtimeConn = TestDatabase.RequireConnectionString();
        var migrationConn = TestDatabase.RequireMigrationConnectionString();

        var runtimeBuilder = new MySqlConnectionStringBuilder(runtimeConn);
        var migrationBuilder = new MySqlConnectionStringBuilder(migrationConn);
        Assert.NotEqual(runtimeBuilder.UserID, migrationBuilder.UserID);
        Assert.Equal("civicpulse_app", runtimeBuilder.UserID);
        Assert.Equal("civicpulse_migrator", migrationBuilder.UserID);

        var runtimeGrants = await ReadGrantsAsync(runtimeConn, ct);
        Assert.Contains(runtimeGrants, g => g.StartsWith("GRANT USAGE ON *.*", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(runtimeGrants, g => g.Contains("ALL PRIVILEGES", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(runtimeGrants, g => g.Contains("WITH GRANT OPTION", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(runtimeGrants, g => g.Contains("CREATE", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(runtimeGrants, g => g.Contains("ALTER", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(runtimeGrants, g => g.Contains("DROP", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(runtimeGrants, g => g.Contains("INDEX", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(runtimeGrants, g => g.Contains("REFERENCES", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(
            runtimeGrants,
            g => g.Contains("SELECT, INSERT, UPDATE, DELETE", StringComparison.OrdinalIgnoreCase)
                 && g.Contains("civicpulse_test", StringComparison.OrdinalIgnoreCase));

        var migrationGrants = await ReadGrantsAsync(migrationConn, ct);
        Assert.Contains(migrationGrants, g => g.StartsWith("GRANT USAGE ON *.*", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(migrationGrants, g => g.Contains("ALL PRIVILEGES", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(migrationGrants, g => g.Contains("WITH GRANT OPTION", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(
            migrationGrants,
            g => g.Contains("CREATE", StringComparison.OrdinalIgnoreCase)
                 && g.Contains("ALTER", StringComparison.OrdinalIgnoreCase)
                 && g.Contains("DROP", StringComparison.OrdinalIgnoreCase)
                 && g.Contains("INDEX", StringComparison.OrdinalIgnoreCase)
                 && g.Contains("REFERENCES", StringComparison.OrdinalIgnoreCase)
                 && g.Contains("civicpulse_test", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    [Trait("Req", "DBO-06")]
    public async Task Runtime_account_cannot_create_alter_drop_or_grant_privileges()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var connection = new MySqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync(ct);

        await AssertCommandDeniedAsync(
            connection,
            "CREATE TABLE _dbo06_forbidden (id BIGINT NOT NULL PRIMARY KEY)",
            ct);
        await AssertCommandDeniedAsync(
            connection,
            "ALTER TABLE departments ADD COLUMN _dbo06_forbidden INT NULL",
            ct);
        await AssertCommandDeniedAsync(
            connection,
            "DROP TABLE complaint_supports",
            ct);
        await AssertCommandDeniedAsync(
            connection,
            "GRANT SELECT ON civicpulse_test.* TO 'civicpulse_app'@'localhost'",
            ct);
    }

    [Fact]
    [Trait("Req", "DBO-06")]
    public async Task Migration_account_can_execute_ddl_on_schema_but_cannot_grant_privileges()
    {
        var ct = TestContext.Current.CancellationToken;
        var migrationConn = TestDatabase.RequireMigrationConnectionString();
        await using var connection = new MySqlConnection(migrationConn);
        await connection.OpenAsync(ct);

        await ExecuteNonQueryAsync(
            connection,
            "CREATE TABLE IF NOT EXISTS _dbo06_migrator_probe (id INT NOT NULL PRIMARY KEY)",
            ct);
        await ExecuteNonQueryAsync(
            connection,
            "ALTER TABLE _dbo06_migrator_probe ADD COLUMN label VARCHAR(20) NULL",
            ct);
        await ExecuteNonQueryAsync(
            connection,
            "DROP TABLE _dbo06_migrator_probe",
            ct);

        await AssertCommandDeniedAsync(
            connection,
            "GRANT SELECT ON civicpulse_test.* TO 'civicpulse_app'@'localhost'",
            ct);
    }

    [Fact]
    [Trait("Req", "DBO-06")]
    [Trait("Req", "IMP-060")]
    public async Task Startup_never_falls_back_to_migration_account_or_runs_migrations_under_runtime_account()
    {
        var ct = TestContext.Current.CancellationToken;

        // 1. Blank ConnectionStrings:Default must fail even when ConnectionStrings:Migration is valid.
        var missingDefaultConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = string.Empty,
                ["ConnectionStrings:Migration"] = _fixture.MigrationConnectionString,
            })
            .Build();
        await using (var missingDefaultProvider = new ServiceCollection()
                         .AddSingleton<IConfiguration>(missingDefaultConfig)
                         .AddLogging()
                         .AddCivicPulsePersistence()
                         .BuildServiceProvider())
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => StartupMigration.ApplyAsync(missingDefaultProvider, "Development", ct));
            Assert.Contains("ConnectionStrings:Default", ex.Message, StringComparison.Ordinal);
        }

        // 2. Unreachable ConnectionStrings:Migration must fail naming ConnectionStrings:Migration without fallback.
        var brokenMigrationConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _fixture.ConnectionString,
                ["ConnectionStrings:Migration"] =
                    "Server=127.0.0.1;Port=1;Database=civicpulse_test;User ID=civicpulse_migrator;Password=bad;CharSet=utf8mb4",
            })
            .Build();
        await using (var brokenMigrationProvider = new ServiceCollection()
                         .AddSingleton<IConfiguration>(brokenMigrationConfig)
                         .AddLogging()
                         .AddCivicPulsePersistence()
                         .BuildServiceProvider())
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => StartupMigration.ApplyAsync(brokenMigrationProvider, "Development", ct));
            Assert.Contains("ConnectionStrings:Migration", ex.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("bad", ex.Message, StringComparison.Ordinal);
        }

        // 3. When schema has pending migrations and ConnectionStrings:Migration is absent, runtime refuses DDL
        //    and then MigrationConnectionString restores the schema cleanly.
        await using (var migProvider = _fixture.CreateMigrationProvider())
        await using (var migScope = migProvider.CreateAsyncScope())
        {
            var migDb = migScope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await MigrationHarness.ResetSchemaAsync(migDb, ct);
        }

        try
        {
            var noMigrationConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = _fixture.ConnectionString,
                    ["ConnectionStrings:Migration"] = string.Empty,
                })
                .Build();
            await using var runtimeOnlyProvider = new ServiceCollection()
                .AddSingleton<IConfiguration>(noMigrationConfig)
                .AddLogging()
                .AddCivicPulsePersistence()
                .BuildServiceProvider();

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => StartupMigration.ApplyAsync(runtimeOnlyProvider, "Development", ct));
            Assert.Contains("ConnectionStrings:Migration", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            var restoreConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = _fixture.ConnectionString,
                    ["ConnectionStrings:Migration"] = _fixture.MigrationConnectionString,
                })
                .Build();
            await using var restoreProvider = new ServiceCollection()
                .AddSingleton<IConfiguration>(restoreConfig)
                .AddLogging()
                .AddCivicPulsePersistence()
                .BuildServiceProvider();
            await StartupMigration.ApplyAsync(restoreProvider, "Development", ct);
        }
    }

    [Fact]
    [Trait("Req", "DBO-06")]
    public async Task Administrator_bootstrap_succeeds_under_least_privilege_runtime_account()
    {
        var ct = TestContext.Current.CancellationToken;
        await _fixture.ResetAsync(ct);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Admin:Email"] = "bootstrap-dbo06@example.com",
                ["Admin:Password"] = "BootstrapPass#2026",
                ["Admin:DisplayName"] = "Bootstrap Admin",
            })
            .Build();

        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IPasswordHasher, BcryptPasswordHasher>()
            .AddCivicPulsePersistence(_fixture.ConnectionString)
            .BuildServiceProvider();

        await BootstrapAdministrator.RunAsync(provider, configuration, _fixture.TimeProvider, ct);
        // Second invocation is an idempotent no-op under the same DML-only runtime account.
        await BootstrapAdministrator.RunAsync(provider, configuration, _fixture.TimeProvider, ct);

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var admin = await db.Users.AsNoTracking()
            .SingleAsync(u => u.Email == "bootstrap-dbo06@example.com", ct);
        Assert.Equal("Bootstrap Admin", admin.DisplayName);
    }

    private static async Task<IReadOnlyList<string>> ReadGrantsAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SHOW GRANTS FOR CURRENT_USER()";
        var grants = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            grants.Add(reader.GetString(0));
        }

        return grants;
    }

    private static async Task ExecuteNonQueryAsync(
        MySqlConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task AssertCommandDeniedAsync(
        MySqlConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var ex = await Assert.ThrowsAsync<MySqlException>(
            () => command.ExecuteNonQueryAsync(cancellationToken));

        // 1142 = ER_TABLEACCESS_DENIED_ERROR, 1044 = ER_DBACCESS_DENIED_ERROR, 1227 = ER_SPECIFIC_ACCESS_DENIED_ERROR
        Assert.Contains(ex.Number, _privilegeDeniedErrorNumbers);
    }
}
