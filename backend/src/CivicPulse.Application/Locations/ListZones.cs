namespace CivicPulse.Application.Locations;

/// <summary>API-08 zones plus Other areas (TRD §9.4).</summary>
public sealed class ListZones
{
    private readonly IGazetteer _gazetteer;

    public ListZones(IGazetteer gazetteer)
    {
        _gazetteer = gazetteer;
    }

    public ZonesResult Execute()
    {
        var city = _gazetteer.City;
        var zones = _gazetteer.Zones
            .Select(zone =>
            {
                var inZone = _gazetteer.Localities
                    .Where(l => string.Equals(l.ZoneCode, zone.Code, StringComparison.Ordinal))
                    .ToArray();
                var (lat, lon) = ZoneCentreCalculator.MeanOf(inZone, city.CentreLat, city.CentreLon);
                return new ZoneItem(
                    zone.Code,
                    zone.NameEn,
                    zone.NameHi,
                    new ZoneCentre(lat, lon),
                    inZone.Length);
            })
            .ToArray();

        return new ZonesResult(
            zones,
            new OtherZoneItem(
                ZoneResolver.OtherZoneCode,
                ZoneResolver.OtherNameEn,
                ZoneResolver.OtherNameHi));
    }
}

public sealed record ZonesResult(IReadOnlyList<ZoneItem> Zones, OtherZoneItem Other);

public sealed record ZoneItem(
    string Code,
    string NameEn,
    string NameHi,
    ZoneCentre Centre,
    int LocalityCount);

public sealed record ZoneCentre(double Lat, double Lon);

public sealed record OtherZoneItem(string Code, string NameEn, string NameHi);
