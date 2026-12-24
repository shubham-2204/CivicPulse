using System.Data;
using System.Globalization;
using CivicPulse.Application.Insights;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>MySQL sub-second average for verified closure (TRD §17.4).</summary>
public sealed class EfClosedComplaintAggregates : IClosedComplaintAggregates
{
    private const string AverageSql =
        """
        SELECT AVG(TIMESTAMPDIFF(MICROSECOND, created_at, closed_at) / 1000000.0)
        FROM complaints
        WHERE deleted_at IS NULL
          AND status = 'CLOSED'
          AND closed_at IS NOT NULL
          AND (@officerId IS NULL OR assigned_officer_id = @officerId)
        """;

    private const string ReporterAverageSql =
        """
        SELECT AVG(TIMESTAMPDIFF(MICROSECOND, created_at, closed_at) / 1000000.0)
        FROM complaints
        WHERE deleted_at IS NULL
          AND status = 'CLOSED'
          AND closed_at IS NOT NULL
          AND (
                reporter_id = @reporterId
                OR reporter_fingerprint = @fingerprint COLLATE utf8mb4_0900_as_ci
              )
        """;

    private readonly CivicPulseDbContext _db;

    public EfClosedComplaintAggregates(CivicPulseDbContext db)
    {
        _db = db;
    }

    public Task<double?> AverageClosureSecondsAsync(
        CancellationToken cancellationToken = default) =>
        AverageClosureSecondsCoreAsync(
            officerId: null,
            reporterId: null,
            reporterFingerprint: null,
            cancellationToken);

    public Task<double?> AverageClosureSecondsForOfficerAsync(
        long officerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(officerId);
        return AverageClosureSecondsCoreAsync(
            officerId,
            reporterId: null,
            reporterFingerprint: null,
            cancellationToken);
    }

    public Task<double?> AverageClosureSecondsForReporterAsync(
        long reporterId,
        string reporterFingerprint,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reporterId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reporterFingerprint);
        return AverageClosureSecondsCoreAsync(
            officerId: null,
            reporterId,
            reporterFingerprint,
            cancellationToken);
    }

    private async Task<double?> AverageClosureSecondsCoreAsync(
        long? officerId,
        long? reporterId,
        string? reporterFingerprint,
        CancellationToken cancellationToken)
    {
        var connection = _db.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            if (reporterId is long rid)
            {
                command.CommandText = ReporterAverageSql;
                var reporter = command.CreateParameter();
                reporter.ParameterName = "@reporterId";
                reporter.Value = rid;
                command.Parameters.Add(reporter);

                var fingerprint = command.CreateParameter();
                fingerprint.ParameterName = "@fingerprint";
                fingerprint.Value = reporterFingerprint!;
                command.Parameters.Add(fingerprint);
            }
            else
            {
                command.CommandText = AverageSql;
                var officer = command.CreateParameter();
                officer.ParameterName = "@officerId";
                officer.Value = officerId is long oid ? oid : DBNull.Value;
                command.Parameters.Add(officer);
            }

            var scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is null or DBNull)
            {
                return null;
            }

            return Convert.ToDouble(scalar, CultureInfo.InvariantCulture);
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }
}
