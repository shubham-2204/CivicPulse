using CivicPulse.Application.Locations;

namespace CivicPulse.Api.Contracts;

public sealed record LocalitySearchResponse(IReadOnlyList<LocalitySearchItem> Items);

public sealed record AddressSearchResponse(
    IReadOnlyList<AddressSearchItem> Items,
    bool ExternalAvailable);

public sealed record ReverseGeocodeResponse(
    string Source,
    string? Address,
    NearestLocalityItem? NearestLocality,
    double Lat,
    double Lon);
