using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// TRD §30.4 step 3: connect and <c>MigrateAsync</c>; warn when max_allowed_packet &lt; 64 MiB.
/// Secrets validation / bootstrap / demo seed arrive in later tasks.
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
            "Database migration failed. Check ConnectionStrings:Default.");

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

        try
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();

            if (!await db.Database.CanConnectAsync(cancellationToken))
            {
                throw new InvalidOperationException(
                    "Cannot connect to MySQL. Check ConnectionStrings:Default.");
            }

            await db.Database.MigrateAsync(cancellationToken);
            await WarnIfMaxAllowedPacketLowAsync(db, logger, cancellationToken);
        }
        catch (InvalidOperationException exception)
            when (exception.Message.Contains("ConnectionStrings:Default", StringComparison.Ordinal))
        {
            _logStartupFailed(logger, exception);
            throw;
        }
        catch (Exception exception)
        {
            _logMigrationFailed(logger, exception);
            throw new InvalidOperationException(
                "Database migration failed. Check ConnectionStrings:Default.",
                exception);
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
