using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MySql.Data.MySqlClient;
using Respawn;

namespace CivicPulse.IntegrationTests.Persistence;

/// <summary>
/// Shared MySQL fixture: migrate once using the migration account, Respawn between tests,
/// and run application/API tests under the DML-only runtime account (IMP-063, S-14, DBO-06).
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    internal const string TestSchema = "civicpulse_test";

    private Respawner? _respawner;
    private ServiceProvider? _migrationProvider;

    public string ConnectionString { get; private set; } = null!;

    public string MigrationConnectionString { get; private set; } = null!;

    // Must stay near wall-clock so HttpClient CookieContainer accepts Expires on cp_session.
    public FakeTimeProvider TimeProvider { get; } = new(DateTimeOffset.UtcNow);

    public async ValueTask InitializeAsync()
    {
        ConnectionString = TestDatabase.RequireConnectionString();
        MigrationConnectionString = TestDatabase.TryGetMigrationConnectionString() ?? ConnectionString;

        _migrationProvider = new ServiceCollection()
            .AddCivicPulsePersistence(MigrationConnectionString)
            .BuildServiceProvider();

        await using (var scope = _migrationProvider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await EnsureCivicPulseTestAsync(db);
            // Prior interrupted runs can leave tables without history; always rebuild cleanly.
            await MigrationHarness.ResetSchemaAsync(db);
            await db.Database.MigrateAsync();
        }

        // Also guard that the runtime connection points to civicpulse_test only.
        await using (var runtimeProvider = CreateProvider())
        await using (var runtimeScope = runtimeProvider.CreateAsyncScope())
        {
            var runtimeDb = runtimeScope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await EnsureCivicPulseTestAsync(runtimeDb);
        }

        await using var connection = new MySqlConnection(MigrationConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.MySql,
                // Without this, the MySQL adapter clears every schema the account can read.
                SchemasToInclude = [TestSchema],
                TablesToIgnore =
                [
                    "__EFMigrationsHistory",
                    "departments",
                    "categories",
                ],
            });
    }

    internal string ResetSql
        => _respawner?.DeleteSql ?? throw new InvalidOperationException("DatabaseFixture was not initialised.");

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        if (_respawner is null)
        {
            throw new InvalidOperationException("DatabaseFixture was not initialised.");
        }

        await using var connection = new MySqlConnection(MigrationConnectionString);
        await connection.OpenAsync(cancellationToken);
        await _respawner.ResetAsync(connection);
    }

    public CivicPulseApiFactory CreateApiFactory()
        => CivicPulseApiFactory.ForDatabase(ConnectionString, TimeProvider);

    public ServiceProvider CreateProvider()
        => new ServiceCollection()
            .AddLogging()
            .AddCivicPulsePersistence(ConnectionString)
            .BuildServiceProvider();

    public ServiceProvider CreateMigrationProvider()
        => new ServiceCollection()
            .AddLogging()
            .AddCivicPulsePersistence(MigrationConnectionString)
            .BuildServiceProvider();

    public async ValueTask DisposeAsync()
    {
        if (_migrationProvider is not null)
        {
            await _migrationProvider.DisposeAsync();
        }
    }

    private static async Task EnsureCivicPulseTestAsync(CivicPulseDbContext db)
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = db.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT DATABASE()";
            var name = (string?)await command.ExecuteScalarAsync();
            if (!string.Equals(name, TestSchema, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"DatabaseFixture refuses '{name}'. Expected {TestSchema}.");
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}

[CollectionDefinition("civicpulse-db")]
public sealed class CivicPulseDbDefinition : ICollectionFixture<DatabaseFixture>;
