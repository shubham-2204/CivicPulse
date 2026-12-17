namespace CivicPulse.Application.Locations;

/// <summary>External address geocoder (TRD §16.3). Failures yield empty results, never throw to callers.</summary>
public interface IGeocoder
{
    Task<GeocodeSearchOutcome> SearchAsync(string query, CancellationToken cancellationToken = default);

    Task<GeocodeReverseOutcome> ReverseAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);
}

public sealed record GeocodeSearchOutcome(bool Available, IReadOnlyList<GeocodeHit> Hits);

public sealed record GeocodeReverseOutcome(bool Available, string? Address, double? Lat, double? Lon);

public sealed record GeocodeHit(string Label, double Lat, double Lon);
