namespace CivicPulse.Application.Locations;

/// <summary>Read-only city gazetteer (TRD §16.1), loaded from <c>Config/jaipur-places.json</c>.</summary>
public interface IGazetteer
{
    GazetteerCity City { get; }

    IReadOnlyList<GazetteerZone> Zones { get; }

    IReadOnlyList<GazetteerLocality> Localities { get; }
}

public sealed record GazetteerCity(
    string Name,
    double CentreLat,
    double CentreLon,
    int ZoneRadiusMeters,
    int LocalityRadiusMeters,
    string NameHi);

public sealed record GazetteerZone(string Code, string NameEn, string NameHi);

public sealed record GazetteerLocality(
    string Code,
    string NameEn,
    string NameHi,
    string ZoneCode,
    double Lat,
    double Lon,
    IReadOnlyList<string> Aliases,
    CoordinateQuality CoordinateQuality);

/// <summary>
/// How a locality point was obtained. Only <see cref="CrossChecked"/> and <see cref="Sourced"/> come
/// directly from a public source; the others are stand-ins and must never be shown as verified.
/// </summary>
public enum CoordinateQuality
{
    Unspecified,
    CrossChecked,
    Sourced,
    Approximate,
    Inferred,
}
