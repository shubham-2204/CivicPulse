using CivicPulse.Application.Locations;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Locations;

namespace CivicPulse.UnitTests.Locations;

public sealed class ZoneResolverTests
{
    private static readonly System.Text.Json.JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Fact]
    [Trait("Req", "IMP-105")]
    [Trait("Req", "BR-LOC-01")]
    public void Resolve_returns_nearest_zone_within_radius()
    {
        var gazetteer = new JsonGazetteer(InventedFixture());
        var resolver = new ZoneResolver(gazetteer);

        var result = resolver.Resolve(26.91, 75.78);
        Assert.Equal("Z1", result.ZoneCode);
        Assert.Equal("L1", result.LocalityCode);
        Assert.True(result.DistanceMetres < Limits.ZoneRadiusMeters);
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Resolve_returns_other_when_outside_radius()
    {
        var gazetteer = new JsonGazetteer(InventedFixture());
        var resolver = new ZoneResolver(gazetteer);

        var result = resolver.Resolve(0, 0);
        Assert.Equal(ZoneResolver.OtherZoneCode, result.ZoneCode);
        Assert.Null(result.LocalityCode);
        Assert.True(result.DistanceMetres > Limits.ZoneRadiusMeters);
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Validator_rejects_unknown_zone_code()
    {
        var document = InventedFixture();
        document.Localities[0].ZoneCode = "MISSING";
        Assert.False(GazetteerValidator.TryValidate(document, out _));
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Production_file_test_runs_only_when_file_exists()
    {
        var path = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            "src",
            "CivicPulse.Api",
            "Config",
            "jaipur-places.json");
        path = Path.GetFullPath(path);

        if (!File.Exists(path))
        {
            // OI-05: shipped gazetteer is not created until the owner decides provenance.
            return;
        }

        var json = File.ReadAllText(path);
        var document = System.Text.Json.JsonSerializer.Deserialize<GazetteerDocument>(
            json,
            _jsonOptions);
        Assert.NotNull(document);
        GazetteerValidator.ValidateOrThrow(document!);
        Assert.Equal(12, document!.Zones.Count);
        Assert.Equal(116, document.Localities.Count);
    }

    private static GazetteerDocument InventedFixture() =>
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
                    NameEn = "Locality One",
                    NameHi = "इलाका एक",
                    ZoneCode = "Z1",
                    Lat = 26.912,
                    Lon = 75.787,
                },
                new GazetteerLocalityDto
                {
                    Code = "L2",
                    NameEn = "Locality Two",
                    NameHi = "इलाका दो",
                    ZoneCode = "Z2",
                    Lat = 26.95,
                    Lon = 75.85,
                },
            ],
        };
}
