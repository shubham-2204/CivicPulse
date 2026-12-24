namespace CivicPulse.Infrastructure.Configuration;

public sealed class MapLayerOptions
{
    public string UrlTemplate { get; set; } = string.Empty;

    public string Attribution { get; set; } = string.Empty;

    public int MaxZoom { get; set; } = 19;
}
