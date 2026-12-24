using CivicPulse.Application.Locations;

namespace CivicPulse.Api.Contracts;

public sealed record ZonesResponse(
    IReadOnlyList<ZoneItem> Zones,
    OtherZoneItem Other);
