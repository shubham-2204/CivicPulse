using System.Data;
using System.Globalization;
using CivicPulse.Application.Administration;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>MySQL TIMESTAMPDIFF average for verified closure (TRD §17.4).</summary>
public sealed class EfClosedComplaintAggregates : IClosedComplaintAggregates
{
    private readonly CivicPulseDbContext _db;

    public EfClosedComplaintAggregates(CivicPulseDbContext db)
    {
        _db = db;
    }

    public Task<double?> AverageClosureSecondsAsync(
        CancellationToken cancellationToken = default) =>
        AverageCoreAsync(officerId: null, cancellationToken);

    public Task<double?> AverageClosureSecondsForOfficerAsync(
        long officerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(officerId);
        return AverageCoreAsync(officerId, cancellationToken);
    }

    public async Task<double?> AverageClosureSecondsForReporterAsync(
        long reporterId,
        string reporterFingerprint,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reporterId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reporterFingerprint);

        var rows = await _db.Complaints.AsNoTracking()
            .Where(c => c.DeletedAt == null
                && c.Status == ComplaintStatus.Closed
                && c.ClosedAt != null
                && (c.ReporterId == reporterId || c.ReporterFingerprint == reporterFingerprint))
            .Select(c => new { c.CreatedAt, ClosedAt = c.ClosedAt!.Value })
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
        {
            return null;
        }

        return rows.Average(r => (r.ClosedAt - r.CreatedAt).TotalSeconds);
    }

    private async Task<double?> AverageCoreAsync(
        long? officerId,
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
            command.CommandText =
                """
                SELECT AVG(TIMESTAMPDIFF(SECOND, created_at, closed_at))
                FROM complaints
                WHERE deleted_at IS NULL
                  AND status = 'CLOSED'
                  AND closed_at IS NOT NULL
                  AND (@officerId IS NULL OR assigned_officer_id = @officerId)
                """;
            var officer = command.CreateParameter();
            officer.ParameterName = "@officerId";
            officer.Value = officerId is long id ? id : DBNull.Value;
            command.Parameters.Add(officer);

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
