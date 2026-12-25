using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Geography;

namespace CivicPulse.Application.Locations;

/// <summary>Local plus external address search.</summary>
public sealed class SearchAddresses
{
    /// <summary>Fewer characters than the search minimum yield an empty list and skip the external call.</summary>
    public const int MinLength = 3;

    public const int LocalMax = 5;
    public const int TotalMax = 8;
    public const int DedupeMetres = 50;

    private readonly IGeocoder _geocoder;
    private readonly SearchLocalities _localities;

    public SearchAddresses(IGeocoder geocoder, SearchLocalities localities)
    {
        _geocoder = geocoder;
        _localities = localities;
    }

    public async Task<AddressSearchResult> ExecuteAsync(
        string? q,
        CancellationToken cancellationToken = default)
    {
        var trimmed = q?.Trim() ?? string.Empty;
        if (trimmed.Length > SearchLocalities.QueryMaxLength)
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]> { ["q"] = ["TOO_LONG"] });
        }

        if (trimmed.Length < MinLength)
        {
            return new AddressSearchResult([], ExternalAvailable: true);
        }

        var local = _localities.Execute(trimmed).Items
            .Take(LocalMax)
            .Select(item => new AddressSearchItem(item.LabelEn, item.Lat, item.Lon, "LOCAL"))
            .ToList();

        var external = await _geocoder.SearchAsync(trimmed, cancellationToken);
        var items = new List<AddressSearchItem>(local);
        foreach (var hit in external.Hits)
        {
            if (items.Count >= TotalMax)
            {
                break;
            }

            if (IsDuplicate(items, hit))
            {
                continue;
            }

            items.Add(new AddressSearchItem(hit.Label, hit.Lat, hit.Lon, "EXTERNAL"));
        }

        return new AddressSearchResult(items, external.Available);
    }

    private static bool IsDuplicate(IReadOnlyList<AddressSearchItem> existing, GeocodeHit hit)
    {
        foreach (var item in existing)
        {
            if (!string.Equals(item.Label, hit.Label, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var metres = GeoDistance.MetresBetween(item.Lat, item.Lon, hit.Lat, hit.Lon);
            if (metres <= DedupeMetres)
            {
                return true;
            }
        }

        return false;
    }
}

public sealed record AddressSearchResult(
    IReadOnlyList<AddressSearchItem> Items,
    bool ExternalAvailable);

public sealed record AddressSearchItem(string Label, double Lat, double Lon, string Source);
