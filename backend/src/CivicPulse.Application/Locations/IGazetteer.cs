namespace CivicPulse.Application.Locations;

/// <summary>Read-only city gazetteer (TRD §16.1). Production file awaits OI-05.</summary>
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
    int LocalityRadiusMeters);

public sealed record GazetteerZone(string Code, string NameEn, string NameHi);

public sealed record GazetteerLocality(
    string Code,
    string NameEn,
    string NameHi,
    string ZoneCode,
    double Lat,
    double Lon);
