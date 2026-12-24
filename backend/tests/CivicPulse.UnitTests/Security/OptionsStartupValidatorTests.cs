using CivicPulse.Infrastructure.Configuration;
using CivicPulse.Infrastructure.Seeding;
using Microsoft.Extensions.Configuration;

namespace CivicPulse.UnitTests.Security;

public sealed class OptionsStartupValidatorTests
{
    [Fact]
    [Trait("Req", "IMP-082")]
    public void GoodDefaults_HaveNoProblems()
    {
        var problems = OptionsStartupValidator.CollectProblems(BuildConfig(), "Development");
        Assert.Empty(problems);
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    [Trait("Req", "IMP-083")]
    public void Admin_OnlyEmail_Refuses()
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig(("Admin:Email", "admin@example.com")),
            "Development");
        Assert.Contains(problems, p => p.Contains("Admin:Password", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Admin_PlaceholderPassword_Refuses()
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig(
                ("Admin:Email", "admin@example.com"),
                ("Admin:Password", "changeme-please-now")),
            "Development");
        Assert.Contains(problems, p => p.Contains("placeholder", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(problems, p => p.Contains("changeme-please-now", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Admin_DemoPassword_RefusesAsPlaceholder()
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig(
                ("Admin:Email", "admin@example.com"),
                ("Admin:Password", DemoCredentials.Password)),
            "Development");
        Assert.Contains(problems, p => p.Contains("placeholder", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(problems, p => p.Contains(DemoCredentials.Password, StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Geocoder_HttpNonLoopback_Refuses()
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig(("Geocoder:BaseUrl", "http://example.com")),
            "Development");
        Assert.Contains(problems, p => p.Contains("Geocoder:BaseUrl", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Maps_MissingPlaceholders_Refuse()
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig(("Maps:Street:UrlTemplate", "https://tiles.example.com/map.png")),
            "Development");
        Assert.Contains(problems, p => p.Contains("Maps:Street:UrlTemplate", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Demo_NonLoopbackBinding_Refuses()
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig(("Demo:Enabled", "true")),
            "Development",
            ["https://192.168.1.10:7080"]);
        Assert.Contains(problems, p => p.Contains("Demo:Enabled", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Demo_LoopbackBinding_AllowedInDevelopment()
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig(("Demo:Enabled", "true")),
            "Development",
            ["https://127.0.0.1:7080"]);
        Assert.Empty(problems);
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    [Trait("Req", "IMP-105")]
    public void Gazetteer_file_with_lat_lon_fields_is_accepted()
    {
        var path = WriteTempGazetteer(
            """{"zones":[{"code":"Z1","nameEn":"Zone","nameHi":"क्षेत्र"}],"localities":[{"code":"L1","nameEn":"Place","nameHi":"स्थान","zoneCode":"Z1","lat":26.9,"lon":75.8}]}""");
        try
        {
            var problems = OptionsStartupValidator.CollectProblems(
                BuildConfig(("Locations:FilePath", path)), "Development");
            Assert.Empty(problems);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [Trait("Req", "IMP-082")]
    [Trait("Req", "IMP-105")]
    [InlineData("not json")]
    [InlineData("""{"zones":[{"code":"Z1","nameEn":"Zone","nameHi":"क्षेत्र"}],"localities":[{"code":"L1","nameEn":"Place","nameHi":"स्थान","zoneCode":"Z9","lat":26.9,"lon":75.8}]}""")]
    public void Invalid_gazetteer_file_is_reported_by_setting_name(string content)
    {
        var path = WriteTempGazetteer(content);
        try
        {
            var problems = OptionsStartupValidator.CollectProblems(
                BuildConfig(("Locations:FilePath", path)), "Development");
            Assert.Contains(problems, p => p.StartsWith("Configuration setting 'Locations:FilePath'", StringComparison.Ordinal));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Missing_gazetteer_file_is_reported()
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig(("Locations:FilePath", "Config/does-not-exist.json")), "Development");
        Assert.Contains(problems, p => p.Contains("Locations:FilePath", StringComparison.Ordinal));
    }

    [Theory]
    [Trait("Req", "IMP-082")]
    [InlineData("Security:SessionMinutes", "eight-hours")]
    [InlineData("Security:CookieSecure", "maybe")]
    [InlineData("Demo:Enabled", "yes")]
    public void Malformed_integer_or_boolean_is_reported_by_setting_name(string key, string value)
    {
        var problems = OptionsStartupValidator.CollectProblems(
            BuildConfig((key, value)), "Development");
        Assert.Contains(problems, p => p.Contains(key, StringComparison.Ordinal));
        Assert.DoesNotContain(problems, p => p.Contains(value, StringComparison.Ordinal));
    }

    private static string WriteTempGazetteer(string content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"civicpulse-gazetteer-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, content);
        return path;
    }

    private static IConfiguration BuildConfig(params (string Key, string Value)[] overrides)
    {
        var values = new Dictionary<string, string?>
        {
            ["Geocoder:BaseUrl"] = "https://photon.komoot.io",
            ["Maps:Street:UrlTemplate"] = "https://tile.openstreetmap.org/{z}/{x}/{y}.png",
            ["Maps:Satellite:UrlTemplate"] =
                "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}",
            ["Security:SessionMinutes"] = "30",
            ["Security:CookieSecure"] = "true",
            ["Demo:Enabled"] = "false",
            ["Locations:FilePath"] = "",
        };

        foreach (var (key, value) in overrides)
        {
            values[key] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
