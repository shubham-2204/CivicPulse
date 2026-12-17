using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.IntegrationTests.Persistence;

/// <summary>
/// IMP-061 harness: apply migrations to an empty civicpulse_test schema.
/// A later migration extends <see cref="ApplyUpgradeWithExistingRowsAsync"/> once one exists.
/// </summary>
public static class MigrationHarness
{
    public static async Task ResetSchemaAsync(
        CivicPulseDbContext db,
        CancellationToken cancellationToken = default)
    {
        await EnsureTestDatabaseAsync(db, cancellationToken);

        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = db.Database.GetDbConnection();
            await using (var disable = connection.CreateCommand())
            {
                disable.CommandText = "SET FOREIGN_KEY_CHECKS = 0";
                await disable.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var list = connection.CreateCommand())
            {
                list.CommandText =
                    """
                    SELECT TABLE_NAME
                    FROM information_schema.TABLES
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_TYPE = 'BASE TABLE'
                    """;
                await using var reader = await list.ExecuteReaderAsync(cancellationToken);
                var tables = new List<string>();
                while (await reader.ReadAsync(cancellationToken))
                {
                    tables.Add(reader.GetString(0));
                }

                await reader.DisposeAsync();

                foreach (var table in tables)
                {
                    await using var drop = connection.CreateCommand();
                    drop.CommandText = $"DROP TABLE IF EXISTS `{table.Replace("`", "``", StringComparison.Ordinal)}`";
                    await drop.ExecuteNonQueryAsync(cancellationToken);
                }
            }

            await using (var enable = connection.CreateCommand())
            {
                enable.CommandText = "SET FOREIGN_KEY_CHECKS = 1";
                await enable.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    public static async Task ApplyInitialMigrationAsync(
        CivicPulseDbContext db,
        CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>
    /// Placeholder for a future second migration applied on top of seeded rows.
    /// Until a second migration exists, this only re-runs MigrateAsync (no-op).
    /// </summary>
    public static Task ApplyUpgradeWithExistingRowsAsync(
        CivicPulseDbContext db,
        CancellationToken cancellationToken = default)
        => db.Database.MigrateAsync(cancellationToken);

    private static async Task EnsureTestDatabaseAsync(
        CivicPulseDbContext db,
        CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = db.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT DATABASE()";
            var name = (string?)await command.ExecuteScalarAsync(cancellationToken);
            if (!string.Equals(name, "civicpulse_test", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Migration harness refuses to run against '{name}'. Expected civicpulse_test.");
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
