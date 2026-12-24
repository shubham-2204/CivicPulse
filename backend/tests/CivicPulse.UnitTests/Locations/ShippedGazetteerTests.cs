using System.Text.Json;
using CivicPulse.Application.Locations;
using CivicPulse.Domain;
using CivicPulse.Domain.Geography;
using CivicPulse.Infrastructure.Locations;

namespace CivicPulse.UnitTests.Locations;

/// <summary>The shipped Jaipur gazetteer (TRD §16.1; PRD Appendix B; data report docs/gazetteer).</summary>
public sealed class ShippedGazetteerTests
{
    private static readonly Lazy<string> _path = new(FindShippedFile);

    private static string ShippedPath => _path.Value;

    [Fact]
    [Trait("Req", "IMP-105")]
    [Trait("Req", "OI-05")]
    public void Shipped_file_passes_validation_with_12_zones_and_116_localities()
    {
        var document = JsonGazetteer.Read(ShippedPath);
        Assert.NotNull(document);
        GazetteerValidator.ValidateOrThrow(document!);
        Assert.Equal(12, document!.Zones.Count);
        Assert.Equal(116, document.Localities.Count);
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    [Trait("Req", "BR-LOC-02")]
    public void Per_zone_locality_counts_match_the_product_model()
    {
        var expected = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["WALLED_CITY"] = 22,
            ["HAWA_MAHAL_AMER"] = 9,
            ["CIVIL_LINES"] = 16,
            ["ADARSH_NAGAR"] = 14,
            ["MALVIYA_NAGAR"] = 12,
            ["MANSAROVAR"] = 10,
            ["SANGANER"] = 5,
            ["JAGATPURA"] = 4,
            ["VAISHALI_NAGAR"] = 9,
            ["JHOTWARA"] = 5,
            ["VIDHYADHAR_NAGAR"] = 7,
            ["MURLIPURA"] = 3,
        };

        var gazetteer = Load();
        Assert.Equal(expected.Keys.Order(StringComparer.Ordinal), gazetteer.Zones.Select(z => z.Code).Order(StringComparer.Ordinal));
        foreach (var (zone, count) in expected)
        {
            Assert.Equal(count, gazetteer.Localities.Count(l => l.ZoneCode == zone));
        }
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Every_locality_is_inside_the_Jaipur_area_and_near_the_city_centre()
    {
        var gazetteer = Load();
        foreach (var locality in gazetteer.Localities)
        {
            Assert.InRange(locality.Lat, 26.70, 27.10);
            Assert.InRange(locality.Lon, 75.55, 76.05);
            var fromCentre = GeoDistance.MetresBetween(
                gazetteer.City.CentreLat, gazetteer.City.CentreLon, locality.Lat, locality.Lon);
            Assert.True(fromCentre < 25_000, $"{locality.Code} is {fromCentre:F0} m from the centre.");
        }
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Every_point_states_its_quality_and_source_and_none_is_unspecified()
    {
        var document = JsonGazetteer.Read(ShippedPath)!;
        var gazetteer = new JsonGazetteer(document);

        Assert.All(gazetteer.Localities, l => Assert.NotEqual(CoordinateQuality.Unspecified, l.CoordinateQuality));
        Assert.All(document.Localities, l => Assert.False(string.IsNullOrWhiteSpace(l.CoordinateSource)));
        Assert.Contains(gazetteer.Localities, l => l.CoordinateQuality == CoordinateQuality.CrossChecked);
        Assert.Contains(gazetteer.Localities, l => l.CoordinateQuality == CoordinateQuality.Approximate);
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void File_declares_demo_status_and_source_attribution()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(ShippedPath));
        var meta = json.RootElement.GetProperty("meta");
        Assert.Equal("DEMO_REFERENCE_DATA", meta.GetProperty("status").GetString());
        var attributions = meta.GetProperty("sources").EnumerateArray()
            .Select(s => s.GetProperty("attribution").GetString())
            .ToArray();
        Assert.Contains("© OpenStreetMap contributors", attributions);
        Assert.All(
            json.RootElement.GetProperty("localities").EnumerateArray(),
            l => Assert.Equal("INFERRED", l.GetProperty("zoneAssignment").GetString()));
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void No_two_localities_share_a_point_or_a_folded_name()
    {
        var localities = Load().Localities;
        for (var i = 0; i < localities.Count; i++)
        {
            for (var j = i + 1; j < localities.Count; j++)
            {
                var metres = GeoDistance.MetresBetween(
                    localities[i].Lat, localities[i].Lon, localities[j].Lat, localities[j].Lon);
                Assert.True(metres >= 100, $"{localities[i].Code} and {localities[j].Code} are {metres:F0} m apart.");
            }
        }

        var names = localities.SelectMany(l => l.Aliases.Append(l.NameEn).Select(n => (SearchTextNormalizer.Normalize(n), l.Code)))
            .Distinct()
            .GroupBy(pair => pair.Item1, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        Assert.Empty(names);
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Hindi_names_are_Devanagari()
    {
        var gazetteer = Load();
        Assert.All(gazetteer.Zones, z => Assert.Contains(z.NameHi, c => c is >= '\u0900' and <= '\u097F'));
        Assert.All(gazetteer.Localities, l => Assert.Contains(l.NameHi, c => c is >= '\u0900' and <= '\u097F'));
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    public void Loading_the_file_twice_gives_identical_data()
    {
        var first = Load();
        var second = Load();
        Assert.Equal(first.Zones, second.Zones);
        Assert.Equal(
            first.Localities.Select(l => (l.Code, l.NameEn, l.NameHi, l.ZoneCode, l.Lat, l.Lon, l.CoordinateQuality, string.Join('|', l.Aliases))),
            second.Localities.Select(l => (l.Code, l.NameEn, l.NameHi, l.ZoneCode, l.Lat, l.Lon, l.CoordinateQuality, string.Join('|', l.Aliases))));
    }

    [Theory]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "BR-LOC-04")]
    [InlineData("Malviya Nag", "malviya-nagar")]
    [InlineData("malviyanagar", "malviya-nagar")]
    [InlineData("Johri", "johari-bazar")]
    [InlineData("Mansarowar", "mansarovar")]
    [InlineData("मानसरोवर", "mansarovar")]
    [InlineData("Banipark", "bani-park")]
    [InlineData("C Scheme", "c-scheme")]
    public void Search_finds_primary_names_aliases_and_Hindi(string query, string expectedCode)
    {
        var result = new SearchLocalities(Load()).Execute(query);
        Assert.Equal(expectedCode, result.Items[0].Code);
        Assert.EndsWith(", Jaipur", result.Items[0].LabelEn, StringComparison.Ordinal);
        Assert.EndsWith(", जयपुर", result.Items[0].LabelHi, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    public void Label_does_not_repeat_a_zone_named_like_its_locality()
    {
        var mansarovar = new SearchLocalities(Load()).Execute("Mansarovar").Items[0];
        Assert.Equal("Mansarovar, Jaipur", mansarovar.LabelEn);
        Assert.Equal("मानसरोवर, जयपुर", mansarovar.LabelHi);

        var johari = new SearchLocalities(Load()).Execute("Johari Bazar").Items[0];
        Assert.Equal("Johari Bazar, Walled City, Jaipur", johari.LabelEn);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    public void Partial_name_lists_every_matching_locality_sorted_by_name()
    {
        var items = new SearchLocalities(Load()).Execute("Malviya").Items;
        Assert.Equal(["malviya-industrial-area", "malviya-nagar"], items.Take(2).Select(i => i.Code));
        Assert.All(items.Skip(2), i => Assert.Equal("MALVIYA_NAGAR", i.ZoneCode));
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    public void Search_returns_at_most_five_and_nothing_for_unknown_or_short_queries()
    {
        var search = new SearchLocalities(Load());
        Assert.InRange(search.Execute("Nagar").Items.Count, 1, Limits.LocalitySearchMaxResults);
        Assert.Empty(search.Execute("Zzqx Unknown").Items);
        Assert.Empty(search.Execute("M").Items);
        Assert.Empty(search.Execute("  ").Items);
    }

    [Theory]
    [Trait("Req", "IMP-105")]
    [Trait("Req", "BR-LOC-03")]
    [InlineData(26.9239, 75.8267, "WALLED_CITY")]
    [InlineData(26.9855, 75.8513, "HAWA_MAHAL_AMER")]
    [InlineData(26.8550, 75.8240, "MALVIYA_NAGAR")]
    [InlineData(26.9095, 75.7390, "VAISHALI_NAGAR")]
    [InlineData(28.6139, 77.2090, "OTHER")]
    public void Zone_resolution_uses_the_shipped_localities(double lat, double lon, string expectedZone)
    {
        var resolution = new ZoneResolver(Load()).Resolve(lat, lon);
        Assert.Equal(expectedZone, resolution.ZoneCode);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "API-08")]
    public void Zone_list_has_twelve_zones_with_centres_in_Jaipur_and_116_localities()
    {
        var result = new ListZones(Load()).Execute();
        Assert.Equal(12, result.Zones.Count);
        Assert.Equal(116, result.Zones.Sum(z => z.LocalityCount));
        Assert.All(result.Zones, z =>
        {
            Assert.InRange(z.Centre.Lat, 26.70, 27.10);
            Assert.InRange(z.Centre.Lon, 75.55, 76.05);
            Assert.False(string.IsNullOrWhiteSpace(z.NameHi));
        });
    }

    private static JsonGazetteer Load() => new(JsonGazetteer.Read(ShippedPath)!);

    private static string FindShippedFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName, "backend", "src", "CivicPulse.Api", "Config", "jaipur-places.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            candidate = Path.Combine(directory.FullName, "src", "CivicPulse.Api", "Config", "jaipur-places.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("The shipped gazetteer Config/jaipur-places.json was not found.");
    }
}
