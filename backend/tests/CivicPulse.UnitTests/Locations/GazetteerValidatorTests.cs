using CivicPulse.Application.Locations;
using CivicPulse.Infrastructure.Locations;

namespace CivicPulse.UnitTests.Locations;

public sealed class GazetteerValidatorTests
{
    [Fact]
    [Trait("Req", "IMP-105")]
    public void Alias_shared_by_two_localities_is_rejected()
    {
        var document = GazetteerTestFixture.Invented();
        document.Localities[0].Aliases = ["Old Town"];
        document.Localities[2].Aliases = ["old-town"];

        Assert.False(GazetteerValidator.TryValidate(document, out var reason));
        Assert.Contains("more than one locality", reason, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Alias_equal_to_another_locality_name_after_folding_is_rejected()
    {
        var document = GazetteerTestFixture.Invented();
        document.Localities[2].Aliases = ["MalviyaNagar"];

        Assert.False(GazetteerValidator.TryValidate(document, out _));
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Duplicate_primary_name_spelled_differently_is_rejected()
    {
        var document = GazetteerTestFixture.Invented();
        document.Localities[1].NameEn = "Malviya-Nagar";

        Assert.False(GazetteerValidator.TryValidate(document, out _));
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Alias_that_repeats_its_own_name_is_accepted()
    {
        var document = GazetteerTestFixture.Invented();
        document.Localities[0].Aliases = ["Malviyanagar"];

        Assert.True(GazetteerValidator.TryValidate(document, out _));
    }

    [Theory]
    [Trait("Req", "IMP-105")]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_alias_is_rejected(string alias)
    {
        var document = GazetteerTestFixture.Invented();
        document.Localities[0].Aliases = [alias];

        Assert.False(GazetteerValidator.TryValidate(document, out _));
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Unknown_coordinate_quality_is_rejected()
    {
        var document = GazetteerTestFixture.Invented();
        document.Localities[0].CoordinateQuality = "OFFICIAL";

        Assert.False(GazetteerValidator.TryValidate(document, out var reason));
        Assert.Contains("coordinateQuality", reason, StringComparison.Ordinal);
    }

    [Theory]
    [Trait("Req", "IMP-105")]
    [InlineData(null, CoordinateQuality.Unspecified)]
    [InlineData("CROSS_CHECKED", CoordinateQuality.CrossChecked)]
    [InlineData("SOURCED", CoordinateQuality.Sourced)]
    [InlineData("APPROXIMATE", CoordinateQuality.Approximate)]
    [InlineData("INFERRED", CoordinateQuality.Inferred)]
    public void Coordinate_quality_is_carried_into_the_loaded_gazetteer(string? value, CoordinateQuality expected)
    {
        var document = GazetteerTestFixture.Invented();
        document.Localities[0].CoordinateQuality = value;

        var gazetteer = new JsonGazetteer(document);
        Assert.Equal(expected, gazetteer.Localities[0].CoordinateQuality);
    }

    [Theory]
    [Trait("Req", "IMP-105")]
    [InlineData(double.NaN, 75.0)]
    [InlineData(26.9, double.PositiveInfinity)]
    [InlineData(91.0, 75.0)]
    [InlineData(26.9, -181.0)]
    public void Invalid_coordinates_are_rejected(double lat, double lon)
    {
        var document = GazetteerTestFixture.Invented();
        document.Localities[0].Lat = lat;
        document.Localities[0].Lon = lon;

        Assert.False(GazetteerValidator.TryValidate(document, out _));
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Missing_file_reads_as_null()
    {
        Assert.Null(JsonGazetteer.Read(Path.Combine(Path.GetTempPath(), "civicpulse-missing-gazetteer.json")));
    }
}
