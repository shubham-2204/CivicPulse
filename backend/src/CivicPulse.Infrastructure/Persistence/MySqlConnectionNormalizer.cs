using MySql.Data.MySqlClient;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// Applies connection settings required by the database: <c>utf8mb4</c> character set.
/// Session <c>+00:00</c> is set by <see cref="SessionTimeZoneInterceptor"/>.
/// </summary>
public static class MySqlConnectionNormalizer
{
    public static string Normalize(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var builder = new MySqlConnectionStringBuilder(connectionString)
        {
            CharacterSet = "utf8mb4",
        };

        return builder.ConnectionString;
    }
}
