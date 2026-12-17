using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
// CivicPulseApiFactory lives in Infrastructure namespace.
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MySql.Data.MySqlClient;
using Respawn;

namespace CivicPulse.IntegrationTests.Persistence;

/// <summary>
/// Shared MySQL fixture: migrate once, Respawn between tests, keep catalogue + history (IMP-063, S-14).
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private Respawner? _respawner;
    private ServiceProvider? _provider;

    public string ConnectionString { get; private set; } = null!;

    // Must stay near wall-clock so HttpClient CookieContainer accepts Expires on cp_session.
    public FakeTimeProvider TimeProvider { get; } = new(DateTimeOffset.UtcNow);

    public async ValueTask InitializeAsync()
    {
        ConnectionString = TestDatabase.RequireConnectionString();

        _provider = new ServiceCollection()
            .AddCivicPulsePersistence(ConnectionString)
            .BuildServiceProvider();

        await using (var scope = _provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await EnsureCivicPulseTestAsync(db);
            // Prior interrupted runs can leave tables without history; always rebuild cleanly.
            await MigrationHarness.ResetSchemaAsync(db);
            await db.Database.MigrateAsync();
        }

        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(
            connection,
            new RespawnerOptions
            {
                DbAdapter = DbAdapter.MySql,
                TablesToIgnore =
                [
                    "__EFMigrationsHistory",
                    "departments",
                    "categories",
                ],
            });
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        if (_respawner is null)
        {
            throw new InvalidOperationException("DatabaseFixture was not initialised.");
        }

        await using var connection = new MySqlConnection(ConnectionString);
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

    public async ValueTask DisposeAsync()
    {
        if (_provider is not null)
        {
            await _provider.DisposeAsync();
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
            if (!string.Equals(name, "civicpulse_test", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"DatabaseFixture refuses '{name}'. Expected civicpulse_test.");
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
