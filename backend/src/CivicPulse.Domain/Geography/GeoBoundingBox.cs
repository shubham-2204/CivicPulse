namespace CivicPulse.Domain.Geography;

/// <summary>Latitude band plus one or two longitude ranges (TRD 18.2 wrap-around).</summary>
public sealed class GeoBoundingBox
{
    public GeoBoundingBox(double minLatitude, double maxLatitude, IReadOnlyList<(double MinLon, double MaxLon)> longitudeRanges)
    {
        MinLatitude = minLatitude;
        MaxLatitude = maxLatitude;
        LongitudeRanges = longitudeRanges;
    }

    public double MinLatitude { get; }

    public double MaxLatitude { get; }

    public IReadOnlyList<(double MinLon, double MaxLon)> LongitudeRanges { get; }

    public bool Contains(double latDegrees, double lonDegrees)
    {
        if (latDegrees < MinLatitude || latDegrees > MaxLatitude)
        {
            return false;
        }

        foreach (var (minLon, maxLon) in LongitudeRanges)
        {
            if (lonDegrees >= minLon && lonDegrees <= maxLon)
            {
                return true;
            }
        }

        return false;
    }
}
