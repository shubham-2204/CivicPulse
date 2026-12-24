using CivicPulse.Domain;
using CivicPulse.Domain.Geography;

namespace CivicPulse.UnitTests.Complaints;

/// <summary>Distance gates used by API-16 (IMP-110).</summary>
public sealed class FindSimilarComplaintsDistanceTests
{
    private const double OriginLat = 26.9124;
    private const double OriginLon = 75.7873;

    [Fact]
    [Trait("Req", "IMP-110")]
    public void Link_radius_is_stricter_than_suggestion_radius()
    {
        Assert.True(DomainLimits.DuplicateLinkRadiusMeters < DomainLimits.DuplicateSuggestionRadiusMeters);
        Assert.Equal(150, DomainLimits.DuplicateLinkRadiusMeters);
        Assert.Equal(250, DomainLimits.DuplicateSuggestionRadiusMeters);
    }

    [Theory]
    [Trait("Req", "IMP-110")]
    [InlineData(249)]
    [InlineData(250)]
    [InlineData(251)]
    public void Haversine_boundary_around_suggestion_radius(double metres)
    {
        var north = OriginLat + (metres / 111_320.0);
        var actual = GeoDistance.MetresBetween(OriginLat, OriginLon, north, OriginLon);
        Assert.InRange(actual, metres - 0.5, metres + 0.5);

        var included = actual <= DomainLimits.DuplicateSuggestionRadiusMeters;
        Assert.Equal(metres <= 250, included);
    }

    [Fact]
    [Trait("Req", "IMP-110")]
    public void Bounding_box_includes_249m_and_excludes_points_well_outside()
    {
        var box = GeoDistance.BoundingBox(OriginLat, OriginLon, DomainLimits.DuplicateSuggestionRadiusMeters);
        var near = OriginLat + (249.0 / 111_320.0);
        var far = OriginLat + (400.0 / 111_320.0);
        Assert.True(box.Contains(near, OriginLon));
        Assert.False(box.Contains(far, OriginLon));
    }
}
