namespace CivicPulse.Infrastructure.Locations;

/// <summary>
/// JSON shape of the gazetteer file (TRD §16.1). The file's <c>meta</c> block and per-locality provenance
/// fields other than those below are documentation only and are not bound.
/// </summary>
public sealed class GazetteerDocument
{
    public GazetteerCityDto? City { get; set; }

    public List<GazetteerZoneDto> Zones { get; set; } = [];

    public List<GazetteerLocalityDto> Localities { get; set; } = [];
}

public sealed class GazetteerCityDto
{
    public string? Name { get; set; }

    public string? NameHi { get; set; }

    public GazetteerCentreDto? Centre { get; set; }

    public int? ZoneRadiusMeters { get; set; }

    public int? LocalityRadiusMeters { get; set; }
}

public sealed class GazetteerCentreDto
{
    public double Lat { get; set; }

    public double Lon { get; set; }
}

public sealed class GazetteerZoneDto
{
    public string Code { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    public string NameHi { get; set; } = string.Empty;
}

public sealed class GazetteerLocalityDto
{
    public string Code { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    public string NameHi { get; set; } = string.Empty;

    public string ZoneCode { get; set; } = string.Empty;

    public double Lat { get; set; }

    public double Lon { get; set; }

    /// <summary>Alternate spellings matched by locality search; optional.</summary>
    public List<string>? Aliases { get; set; }

    /// <summary>CROSS_CHECKED, SOURCED, APPROXIMATE or INFERRED; optional.</summary>
    public string? CoordinateQuality { get; set; }

    /// <summary>Source reference of the point, for example <c>osm:node/123</c>; optional, informational.</summary>
    public string? CoordinateSource { get; set; }
}
