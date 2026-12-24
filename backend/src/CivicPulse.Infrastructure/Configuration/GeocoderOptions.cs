namespace CivicPulse.Infrastructure.Configuration;

public sealed class GeocoderOptions
{
    public const string SectionName = "Geocoder";

    public string BaseUrl { get; set; } = string.Empty;

    public string UserAgent { get; set; } = string.Empty;
}
