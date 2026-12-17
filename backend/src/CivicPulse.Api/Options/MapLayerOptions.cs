namespace CivicPulse.Api.Options;

public sealed class MapLayerOptions
{
    public string UrlTemplate { get; set; } = string.Empty;

    public string Attribution { get; set; } = string.Empty;

    public int MaxZoom { get; set; } = 19;
}

public sealed class MapsOptions
{
    public const string SectionName = "Maps";

    public MapLayerOptions Street { get; set; } = new();

    public MapLayerOptions Satellite { get; set; } = new();
}
