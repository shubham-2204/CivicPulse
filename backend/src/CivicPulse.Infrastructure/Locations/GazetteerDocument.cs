namespace CivicPulse.Infrastructure.Locations;

/// <summary>JSON shape of the gazetteer file (TRD §16.1).</summary>
public sealed class GazetteerDocument
{
    public GazetteerCityDto? City { get; set; }

    public List<GazetteerZoneDto> Zones { get; set; } = [];

    public List<GazetteerLocalityDto> Localities { get; set; } = [];
}

public sealed class GazetteerCityDto
{
    public string? Name { get; set; }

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
}
