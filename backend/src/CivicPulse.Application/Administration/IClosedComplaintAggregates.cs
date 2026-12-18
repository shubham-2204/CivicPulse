namespace CivicPulse.Application.Administration;

/// <summary>SQL aggregates over Closed, non-deleted complaints (TRD §17.4).</summary>
public interface IClosedComplaintAggregates
{
    /// <summary>
    /// <c>AVG(TIMESTAMPDIFF(SECOND, created_at, closed_at))</c>, or <c>null</c> when none.
    /// </summary>
    Task<double?> AverageClosureSecondsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Same average scoped to complaints assigned to <paramref name="officerId"/>.
    /// </summary>
    Task<double?> AverageClosureSecondsForOfficerAsync(
        long officerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Same average scoped to complaints owned by the citizen account or fingerprint.
    /// </summary>
    Task<double?> AverageClosureSecondsForReporterAsync(
        long reporterId,
        string reporterFingerprint,
        CancellationToken cancellationToken = default);
}
