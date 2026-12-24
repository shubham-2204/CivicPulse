namespace CivicPulse.Infrastructure.Configuration;

public sealed class LocationsOptions
{
    public const string SectionName = "Locations";

    public string FilePath { get; set; } = string.Empty;
}
