namespace CivicPulse.Domain;

/// <summary>
/// Single haversine implementation and longitude-aware bounding box (TRD 18.2, BR-DUP-07, EC-23).
/// Earth radius is <see cref="Limits.EarthRadiusMeters"/>.
/// </summary>
public static class GeoDistance
{
    private const double DegreesToRadians = Math.PI / 180.0;
    private const double RadiansToDegrees = 180.0 / Math.PI;
    private const double CosLatitudeFloor = 0.01;

    /// <summary>Great-circle distance in metres between two WGS-84 points.</summary>
    public static double MetresBetween(double lat1Degrees, double lon1Degrees, double lat2Degrees, double lon2Degrees)
    {
        var lat1 = lat1Degrees * DegreesToRadians;
        var lat2 = lat2Degrees * DegreesToRadians;
        var dLat = (lat2Degrees - lat1Degrees) * DegreesToRadians;
        var dLon = (lon2Degrees - lon1Degrees) * DegreesToRadians;

        var sinHalfLat = Math.Sin(dLat / 2.0);
        var sinHalfLon = Math.Sin(dLon / 2.0);
        var a = (sinHalfLat * sinHalfLat)
            + (Math.Cos(lat1) * Math.Cos(lat2) * sinHalfLon * sinHalfLon);
        var c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
        return Limits.EarthRadiusMeters * c;
    }

    /// <summary>
    /// Bounding box for a radius in metres. When the box crosses ±180°, two longitude ranges are returned.
    /// When |cos(lat)| is below 0.01 there is no longitude limit (full −180…180).
    /// </summary>
    public static GeoBoundingBox BoundingBox(double latDegrees, double lonDegrees, double radiusMetres)
    {
        var deltaLat = (radiusMetres / Limits.EarthRadiusMeters) * RadiansToDegrees;
        var minLat = Math.Max(-90.0, latDegrees - deltaLat);
        var maxLat = Math.Min(90.0, latDegrees + deltaLat);

        var cosLat = Math.Cos(latDegrees * DegreesToRadians);
        if (Math.Abs(cosLat) < CosLatitudeFloor)
        {
            return new GeoBoundingBox(minLat, maxLat, [(-180.0, 180.0)]);
        }

        var deltaLon = deltaLat / cosLat;
        var rawMinLon = lonDegrees - deltaLon;
        var rawMaxLon = lonDegrees + deltaLon;

        if (rawMinLon < -180.0 || rawMaxLon > 180.0)
        {
            // Wrap across the antimeridian → two ranges.
            var west = NormalizeLongitude(rawMinLon);
            var east = NormalizeLongitude(rawMaxLon);
            return new GeoBoundingBox(minLat, maxLat, [(west, 180.0), (-180.0, east)]);
        }

        return new GeoBoundingBox(minLat, maxLat, [(rawMinLon, rawMaxLon)]);
    }

    private static double NormalizeLongitude(double lonDegrees)
    {
        var lon = lonDegrees;
        while (lon < -180.0)
        {
            lon += 360.0;
        }

        while (lon > 180.0)
        {
            lon -= 360.0;
        }

        return lon;
    }
}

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
