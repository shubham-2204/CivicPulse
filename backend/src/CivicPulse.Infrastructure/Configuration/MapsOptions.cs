namespace CivicPulse.Infrastructure.Configuration;

public sealed class MapsOptions
{
    public const string SectionName = "Maps";

    public MapLayerOptions Street { get; set; } = new();

    public MapLayerOptions Satellite { get; set; } = new();
}
