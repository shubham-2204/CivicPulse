using CivicPulse.Application.Locations;
using CivicPulse.Infrastructure.Locations;

namespace CivicPulse.UnitTests.Locations;

public sealed class ListZonesTests
{
    [Fact]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "API-08")]
    public void Lists_zones_with_mean_centre_and_other()
    {
        var list = new ListZones(new JsonGazetteer(GazetteerTestFixture.Invented()));
        var result = list.Execute();

        Assert.Equal(2, result.Zones.Count);
        var z1 = Assert.Single(result.Zones, z => z.Code == "Z1");
        Assert.Equal(2, z1.LocalityCount);
        Assert.InRange(z1.Centre.Lat, 26.91, 26.92);
        Assert.Equal(ZoneResolver.OtherZoneCode, result.Other.Code);
    }
}
