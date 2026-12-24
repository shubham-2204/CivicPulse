using CivicPulse.Domain;
using CivicPulse.Domain.Geography;

namespace CivicPulse.UnitTests.Domain;

public sealed class GeoDistanceTests
{
    private const double OriginLat = 26.9124;
    private const double OriginLon = 75.7873;

    private static double PointNorth(double metres) =>
        OriginLat + ((metres / DomainLimits.EarthRadiusMeters) * (180.0 / Math.PI));

    [Theory]
    [InlineData(149)]
    [InlineData(150)]
    [InlineData(151)]
    [InlineData(249)]
    [InlineData(250)]
    [InlineData(251)]
    [InlineData(2000)]
    [InlineData(4500)]
    [Trait("Req", "BR-DUP-07")]
    public void MetresBetween_KnownNorthOffset(double metres)
    {
        var actual = GeoDistance.MetresBetween(OriginLat, OriginLon, PointNorth(metres), OriginLon);
        Assert.InRange(actual, metres - 0.05, metres + 0.05);
    }

    [Fact]
    [Trait("Req", "BR-DUP-07")]
    public void MetresBetween_SamePoint_IsZero()
    {
        Assert.Equal(0, GeoDistance.MetresBetween(OriginLat, OriginLon, OriginLat, OriginLon), 9);
    }

    [Fact]
    [Trait("Req", "EC-23")]
    public void BoundingBox_WithinAntimeridian_SingleRange()
    {
        var box = GeoDistance.BoundingBox(OriginLat, OriginLon, 250);
        Assert.Single(box.LongitudeRanges);
        Assert.True(box.Contains(OriginLat, OriginLon));
        Assert.True(box.Contains(PointNorth(249), OriginLon));
        Assert.False(box.Contains(PointNorth(10_000), OriginLon));
    }

    [Fact]
    [Trait("Req", "EC-23")]
    public void BoundingBox_CrossingAntimeridian_TwoRanges()
    {
        // 5 km box around 179.99° E must wrap.
        var box = GeoDistance.BoundingBox(0.0, 179.99, 5_000);
        Assert.Equal(2, box.LongitudeRanges.Count);
        Assert.True(box.Contains(0.0, 179.99));
        Assert.True(box.Contains(0.0, -179.99));
        Assert.False(box.Contains(0.0, 0.0));
    }

    [Fact]
    [Trait("Req", "EC-23")]
    public void BoundingBox_NearPole_FullLongitude()
    {
        var box = GeoDistance.BoundingBox(89.9, 10.0, 1_000);
        Assert.Single(box.LongitudeRanges);
        Assert.Equal((-180.0, 180.0), box.LongitudeRanges[0]);
    }
}
