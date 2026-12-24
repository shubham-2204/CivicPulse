using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Geography;

namespace CivicPulse.Application.Locations;

/// <summary>API-15 reverse lookup with gazetteer fallback (TRD §16.3).</summary>
public sealed class ReverseGeocode
{
    public const int FallbackRadiusMeters = 2000;

    private readonly IGazetteer _gazetteer;
    private readonly IGeocoder _geocoder;

    public ReverseGeocode(IGazetteer gazetteer, IGeocoder geocoder)
    {
        _gazetteer = gazetteer;
        _geocoder = geocoder;
    }

    public async Task<ReverseGeocodeResult> ExecuteAsync(
        double? latitude,
        double? longitude,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidCoordinate(latitude, longitude))
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]>
                {
                    ["lat"] = ["INVALID_COORDINATE"],
                    ["lon"] = ["INVALID_COORDINATE"],
                });
        }

        var lat = latitude!.Value;
        var lon = longitude!.Value;
        var external = await _geocoder.ReverseAsync(lat, lon, cancellationToken);
        if (external.Available
            && !string.IsNullOrWhiteSpace(external.Address)
            && external.Lat is not null
            && external.Lon is not null)
        {
            return new ReverseGeocodeResult(
                "EXTERNAL",
                external.Address,
                null,
                lat,
                lon);
        }

        var nearest = FindNearestLocality(lat, lon);
        if (nearest is not null)
        {
            return new ReverseGeocodeResult(
                "NEAREST_LOCALITY",
                Address: null,
                nearest,
                lat,
                lon);
        }

        return new ReverseGeocodeResult("NONE", null, null, lat, lon);
    }

    private NearestLocalityItem? FindNearestLocality(double lat, double lon)
    {
        GazetteerLocality? nearest = null;
        var nearestMetres = double.PositiveInfinity;
        foreach (var locality in _gazetteer.Localities)
        {
            var metres = GeoDistance.MetresBetween(lat, lon, locality.Lat, locality.Lon);
            if (metres < nearestMetres)
            {
                nearestMetres = metres;
                nearest = locality;
            }
        }

        if (nearest is null || nearestMetres > FallbackRadiusMeters)
        {
            return null;
        }

        var zone = _gazetteer.Zones.FirstOrDefault(z =>
            string.Equals(z.Code, nearest.ZoneCode, StringComparison.Ordinal));
        var zoneNameEn = zone?.NameEn ?? nearest.ZoneCode;
        var zoneNameHi = zone?.NameHi ?? nearest.ZoneCode;
        var city = _gazetteer.City;
        return new NearestLocalityItem(
            nearest.Code,
            LocalityLabel.Format(nearest.NameEn, zoneNameEn, city.Name),
            LocalityLabel.Format(nearest.NameHi, zoneNameHi, city.NameHi));
    }

    private static bool IsValidCoordinate(double? lat, double? lon) =>
        lat is not null
        && lon is not null
        && double.IsFinite(lat.Value)
        && double.IsFinite(lon.Value)
        && lat.Value is >= -90 and <= 90
        && lon.Value is >= -180 and <= 180;
}

public sealed record ReverseGeocodeResult(
    string Source,
    string? Address,
    NearestLocalityItem? NearestLocality,
    double Lat,
    double Lon);

public sealed record NearestLocalityItem(string Code, string LabelEn, string LabelHi);
