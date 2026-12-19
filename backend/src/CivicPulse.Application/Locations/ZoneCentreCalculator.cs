namespace CivicPulse.Application.Locations;

/// <summary>
/// Zone-centre mean of locality coordinates (TA-05 / TD-30; owner-approved baseline, OD-2).
/// </summary>
public static class ZoneCentreCalculator
{
    public static (double Lat, double Lon) MeanOf(
        IReadOnlyList<GazetteerLocality> localities,
        double fallbackLat,
        double fallbackLon)
    {
        if (localities.Count == 0)
        {
            return (fallbackLat, fallbackLon);
        }

        double sumLat = 0;
        double sumLon = 0;
        foreach (var locality in localities)
        {
            sumLat += locality.Lat;
            sumLon += locality.Lon;
        }

        return (sumLat / localities.Count, sumLon / localities.Count);
    }
}
