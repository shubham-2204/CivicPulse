using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// Forces the MySQL session time zone to <c>+00:00</c> on every opened connection (TRD 13.1, TD-17).
/// Oracle Connector/NET has no connection-string time-zone option, so this is set in SQL.
/// </summary>
public sealed class SessionTimeZoneInterceptor : DbConnectionInterceptor
{
    private const string SetUtc = "SET time_zone = '+00:00'";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        ExecuteSetTimeZone(connection);
        base.ConnectionOpened(connection, eventData);
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await ExecuteSetTimeZoneAsync(connection, cancellationToken).ConfigureAwait(false);
        await base.ConnectionOpenedAsync(connection, eventData, cancellationToken).ConfigureAwait(false);
    }

    private static void ExecuteSetTimeZone(DbConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = SetUtc;
        command.ExecuteNonQuery();
    }

    private static async Task ExecuteSetTimeZoneAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = SetUtc;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
