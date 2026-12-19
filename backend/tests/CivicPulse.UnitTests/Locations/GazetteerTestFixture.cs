using CivicPulse.Infrastructure.Locations;

namespace CivicPulse.UnitTests.Locations;

internal static class GazetteerTestFixture
{
    public static GazetteerDocument Invented() =>
        new()
        {
            City = new GazetteerCityDto
            {
                Name = "Test City",
                Centre = new GazetteerCentreDto { Lat = 26.91, Lon = 75.78 },
                ZoneRadiusMeters = 4500,
                LocalityRadiusMeters = 2000,
            },
            Zones =
            [
                new GazetteerZoneDto { Code = "Z1", NameEn = "Zone One", NameHi = "क्षेत्र एक" },
                new GazetteerZoneDto { Code = "Z2", NameEn = "Zone Two", NameHi = "क्षेत्र दो" },
            ],
            Localities =
            [
                new GazetteerLocalityDto
                {
                    Code = "L1",
                    NameEn = "Malviya Nagar",
                    NameHi = "मालवीय नगर",
                    ZoneCode = "Z1",
                    Lat = 26.912,
                    Lon = 75.787,
                },
                new GazetteerLocalityDto
                {
                    Code = "L2",
                    NameEn = "Raja Park",
                    NameHi = "राजा पार्क",
                    ZoneCode = "Z1",
                    Lat = 26.915,
                    Lon = 75.790,
                    Aliases = ["Royal Garden"],
                },
                new GazetteerLocalityDto
                {
                    Code = "L3",
                    NameEn = "Amer Fort",
                    NameHi = "आमेर किला",
                    ZoneCode = "Z2",
                    Lat = 26.985,
                    Lon = 75.851,
                },
            ],
        };
}
