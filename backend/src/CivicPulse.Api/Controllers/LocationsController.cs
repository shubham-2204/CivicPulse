using CivicPulse.Api.Security;
using CivicPulse.Application.Locations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-13, API-14, API-15 location search (TRD §9.5).</summary>
[ApiController]
[Route("api/v1/locations")]
[Authorize(Policy = AuthPolicies.AnyUser)]
public sealed class LocationsController : ControllerBase
{
    private readonly SearchLocalities _searchLocalities;
    private readonly SearchAddresses _searchAddresses;
    private readonly ReverseGeocode _reverseGeocode;

    public LocationsController(
        SearchLocalities searchLocalities,
        SearchAddresses searchAddresses,
        ReverseGeocode reverseGeocode)
    {
        _searchLocalities = searchLocalities;
        _searchAddresses = searchAddresses;
        _reverseGeocode = reverseGeocode;
    }

    [HttpGet("localities")]
    public IActionResult Localities([FromQuery] string? q)
    {
        var result = _searchLocalities.Execute(q);
        return Ok(new LocalitySearchResponse(result.Items));
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? q, CancellationToken cancellationToken)
    {
        var result = await _searchAddresses.ExecuteAsync(q, cancellationToken);
        return Ok(new AddressSearchResponse(result.Items, result.ExternalAvailable));
    }

    [HttpGet("reverse")]
    public async Task<IActionResult> Reverse(
        [FromQuery] double? lat,
        [FromQuery] double? lon,
        CancellationToken cancellationToken)
    {
        var result = await _reverseGeocode.ExecuteAsync(lat, lon, cancellationToken);
        return Ok(new ReverseGeocodeResponse(
            result.Source,
            result.Address,
            result.NearestLocality,
            result.Lat,
            result.Lon));
    }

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
}
