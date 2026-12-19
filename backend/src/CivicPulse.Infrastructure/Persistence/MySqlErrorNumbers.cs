using System.Net.Sockets;
using MySql.Data.MySqlClient;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// Recognises MySQL driver error numbers used by concurrency and unique-key handling (TRD §14.3, §22.3).
/// </summary>
public static class MySqlErrorNumbers
{
    public const int DuplicateKey = 1062;

    public const int Deadlock = 1213;

    public const int LockWaitTimeout = 1205;

    public static bool TryGetNumber(Exception? exception, out int number)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is MySqlException mysql)
            {
                number = mysql.Number;
                return true;
            }
        }

        number = 0;
        return false;
    }

    public static bool IsDuplicateKey(Exception? exception)
        => TryGetNumber(exception, out var number) && number == DuplicateKey;

    public static bool IsDuplicateKeyOnConstraint(Exception? exception, string constraintName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(constraintName);

        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is MySqlException mysql
                && mysql.Number == DuplicateKey
                && mysql.Message.Contains(constraintName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsDeadlock(Exception? exception)
        => TryGetNumber(exception, out var number) && number == Deadlock;

    public static bool IsLockWaitTimeout(Exception? exception)
        => TryGetNumber(exception, out var number) && number == LockWaitTimeout;

    /// <summary>
    /// True for lock wait, deadlock (after retry), and connection/timeout failures that map to 503.
    /// </summary>
    public static bool MapsToServiceUnavailable(Exception? exception)
    {
        if (exception is null)
        {
            return false;
        }

        if (IsLockWaitTimeout(exception) || IsDeadlock(exception))
        {
            return true;
        }

        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SocketException or TimeoutException or IOException)
            {
                return true;
            }

            if (current is MySqlException mysql && IsConnectionFailureNumber(mysql.Number))
            {
                return true;
            }
        }

        return false;
    }

    public static bool MapsToInternalDatabaseError(Exception? exception)
    {
        if (exception is null || MapsToServiceUnavailable(exception) || IsDuplicateKey(exception))
        {
            return false;
        }

        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is MySqlException or Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                return true;
            }
        }

        return exception is Microsoft.EntityFrameworkCore.DbUpdateException;
    }

    private static bool IsConnectionFailureNumber(int number) => number is
        1040 or // too many connections
        1042 or // can't get hostname
        1043 or // handshake
        2002 or // can't connect via socket
        2003 or // can't connect to server
        2006 or // server has gone away
        2013;   // lost connection during query
}
