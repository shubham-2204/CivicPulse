using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// TRD §30.4 step 3 &amp; §33.7 DBO-06: verify runtime connection (<c>ConnectionStrings:Default</c>),
/// apply migrations exclusively via <c>ConnectionStrings:Migration</c> when configured, never execute DDL
/// under the runtime account, and warn when <c>max_allowed_packet</c> &lt; 64 MiB.
/// </summary>
public static class StartupMigration
{
    private const long MinMaxAllowedPacketBytes = 64L * 1024L * 1024L;

    private static readonly Action<ILogger, Exception?> _logStartupFailed =
        LoggerMessage.Define(
            LogLevel.Critical,
            new EventId(1, nameof(StartupMigration)),
            "Database start-up failed.");

    private static readonly Action<ILogger, Exception?> _logMigrationFailed =
        LoggerMessage.Define(
            LogLevel.Critical,
            new EventId(2, nameof(StartupMigration)),
            "Database migration failed. Check ConnectionStrings:Migration.");

    private static readonly Action<ILogger, Exception?> _logMaxAllowedPacketLow =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(3, nameof(StartupMigration)),
            "MySQL max_allowed_packet is below 64 MiB. Large evidence writes may fail.");

    public static async Task ApplyAsync(
        IServiceProvider services,
        string environmentName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(environmentName);

        if (string.Equals(environmentName, "Testing", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("CivicPulse.Startup");
        var configuration = services.GetService<IConfiguration>();
        var migrationConnection = configuration?.GetConnectionString("Migration");

        try
        {
            await using var scope = services.CreateAsyncScope();
            var runtimeDb = await ResolveAndVerifyRuntimeDbAsync(scope.ServiceProvider, cancellationToken);

            if (!string.IsNullOrWhiteSpace(migrationConnection))
            {
                await ApplyWithMigrationAccountAsync(
                    scope.ServiceProvider,
                    migrationConnection,
                    cancellationToken);
            }
            else
            {
                await EnsureNoPendingMigrationsAsync(runtimeDb, cancellationToken);
            }

            await WarnIfMaxAllowedPacketLowAsync(runtimeDb, logger, cancellationToken);
        }
        catch (InvalidOperationException exception)
            when (exception.Message.Contains("ConnectionStrings:", StringComparison.Ordinal))
        {
            _logStartupFailed(logger, exception);
            throw;
        }
        catch (Exception exception)
        {
            _logMigrationFailed(logger, exception);
            throw new InvalidOperationException(
                "Database migration failed. Check ConnectionStrings:Migration.",
                exception);
        }
    }

    private static async Task<CivicPulseDbContext> ResolveAndVerifyRuntimeDbAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        try
        {
            var runtimeDb = serviceProvider.GetRequiredService<CivicPulseDbContext>();
            if (!await runtimeDb.Database.CanConnectAsync(cancellationToken))
            {
                throw new InvalidOperationException(
                    "Cannot connect to MySQL. Check ConnectionStrings:Default.");
            }

            return runtimeDb;
        }
        catch (InvalidOperationException exception)
            when (exception.Message.Contains("ConnectionStrings:Default", StringComparison.Ordinal))
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Cannot connect to MySQL. Check ConnectionStrings:Default.",
                exception);
        }
    }

    private static async Task ApplyWithMigrationAccountAsync(
        IServiceProvider serviceProvider,
        string migrationConnection,
        CancellationToken cancellationToken)
    {
        var interceptor = serviceProvider.GetRequiredService<SessionTimeZoneInterceptor>();
        var options = new DbContextOptionsBuilder<CivicPulseDbContext>()
            .UseMySQL(MySqlConnectionNormalizer.Normalize(migrationConnection))
            .AddInterceptors(interceptor)
            .Options;

        await using var migrationDb = new CivicPulseDbContext(options);
        if (!await migrationDb.Database.CanConnectAsync(cancellationToken))
        {
            throw new InvalidOperationException(
                "Cannot connect to MySQL for migrations. Check ConnectionStrings:Migration.");
        }

        await migrationDb.Database.MigrateAsync(cancellationToken);
    }

    private static async Task EnsureNoPendingMigrationsAsync(
        CivicPulseDbContext runtimeDb,
        CancellationToken cancellationToken)
    {
        string[] pending;
        try
        {
            pending = (await runtimeDb.Database.GetPendingMigrationsAsync(cancellationToken)).ToArray();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Cannot verify migration state. Configure ConnectionStrings:Migration to apply pending migrations.",
                exception);
        }

        if (pending.Length > 0)
        {
            throw new InvalidOperationException(
                "Pending database migrations require ConnectionStrings:Migration. "
                + "Normal runtime does not apply migrations using ConnectionStrings:Default.");
        }
    }

    private static async Task WarnIfMaxAllowedPacketLowAsync(
        CivicPulseDbContext db,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = db.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT @@global.max_allowed_packet";
            var value = await command.ExecuteScalarAsync(cancellationToken);
            if (value is not null
                && Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture) < MinMaxAllowedPacketBytes)
            {
                _logMaxAllowedPacketLow(logger, null);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
