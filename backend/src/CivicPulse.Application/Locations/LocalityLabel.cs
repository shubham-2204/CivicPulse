namespace CivicPulse.Application.Locations;

/// <summary>"Locality, Zone, City" display label shared by locality search and reverse lookup.</summary>
public static class LocalityLabel
{
    /// <summary>Omits the zone when it only repeats the locality name (for example "Mansarovar, Mansarovar").</summary>
    public static string Format(string locality, string zone, string city)
        => string.Equals(locality, zone, StringComparison.Ordinal)
            ? $"{locality}, {city}"
            : $"{locality}, {zone}, {city}";
}
