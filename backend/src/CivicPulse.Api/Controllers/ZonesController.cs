using CivicPulse.Application.Locations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-08 zones (TRD §9.4).</summary>
[ApiController]
[Route("api/v1")]
public sealed class ZonesController : ControllerBase
{
    private readonly ListZones _listZones;

    public ZonesController(ListZones listZones)
    {
        _listZones = listZones;
    }

    [HttpGet("zones")]
    [AllowAnonymous]
    public IActionResult Get()
    {
        var result = _listZones.Execute();
        Response.Headers.CacheControl = "public, max-age=300";
        return Ok(new ZonesResponse(result.Zones, result.Other));
    }

    public sealed record ZonesResponse(
        IReadOnlyList<ZoneItem> Zones,
        OtherZoneItem Other);
}
