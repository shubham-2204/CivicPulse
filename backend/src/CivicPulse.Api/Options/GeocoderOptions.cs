namespace CivicPulse.Api.Options;

public sealed class GeocoderOptions
{
    public const string SectionName = "Geocoder";

    public string BaseUrl { get; set; } = string.Empty;

    public string UserAgent { get; set; } = string.Empty;
}
