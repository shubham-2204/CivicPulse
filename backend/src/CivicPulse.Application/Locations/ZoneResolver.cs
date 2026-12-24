using CivicPulse.Domain.Geography;

namespace CivicPulse.Application.Locations;

/// <summary>
/// Nearest-locality zone assignment (PRD BR-LOC-01 to 03; TRD §16.1).
/// Within <see cref="ZoneRadiusMeters"/> → locality zone; otherwise OTHER.
/// </summary>
public sealed class ZoneResolver
{
    public const int ZoneRadiusMeters = 4500;

    public const string OtherZoneCode = "OTHER";
    public const string OtherNameEn = "Other areas";
    public const string OtherNameHi = "अन्य क्षेत्र";

    private readonly IGazetteer _gazetteer;

    public ZoneResolver(IGazetteer gazetteer)
    {
        _gazetteer = gazetteer;
    }

    public ZoneResolution Resolve(double latitude, double longitude)
    {
        if (_gazetteer.Localities.Count == 0)
        {
            return new ZoneResolution(OtherZoneCode, OtherNameEn, OtherNameHi, null, null);
        }

        GazetteerLocality? nearest = null;
        var nearestMetres = double.PositiveInfinity;
        foreach (var locality in _gazetteer.Localities)
        {
            var metres = GeoDistance.MetresBetween(latitude, longitude, locality.Lat, locality.Lon);
            if (metres < nearestMetres)
            {
                nearestMetres = metres;
                nearest = locality;
            }
        }

        if (nearest is null || nearestMetres > ZoneRadiusMeters)
        {
            return new ZoneResolution(OtherZoneCode, OtherNameEn, OtherNameHi, null, nearestMetres);
        }

        var zone = _gazetteer.Zones.FirstOrDefault(z =>
            string.Equals(z.Code, nearest.ZoneCode, StringComparison.Ordinal));

        return new ZoneResolution(
            nearest.ZoneCode,
            zone?.NameEn ?? nearest.ZoneCode,
            zone?.NameHi ?? nearest.ZoneCode,
            nearest.Code,
            nearestMetres);
    }
}

public sealed record ZoneResolution(
    string ZoneCode,
    string ZoneNameEn,
    string ZoneNameHi,
    string? LocalityCode,
    double? DistanceMetres);
