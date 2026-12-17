using CivicPulse.Domain;
using CivicPulse.Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace CivicPulse.UnitTests.Security;

public sealed class RemainingOptionsStartupValidatorTests
{
    [Fact]
    [Trait("Req", "IMP-082")]
    public void GoodDefaults_HaveNoProblems()
    {
        var problems = RemainingOptionsStartupValidator.CollectProblems(BuildConfig(), "Development");
        Assert.Empty(problems);
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    [Trait("Req", "IMP-083")]
    public void Admin_OnlyEmail_Refuses()
    {
        var problems = RemainingOptionsStartupValidator.CollectProblems(
            BuildConfig(("Admin:Email", "admin@example.com")),
            "Development");
        Assert.Contains(problems, p => p.Contains("Admin:Password", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Admin_PlaceholderPassword_Refuses()
    {
        var problems = RemainingOptionsStartupValidator.CollectProblems(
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
        var problems = RemainingOptionsStartupValidator.CollectProblems(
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
        var problems = RemainingOptionsStartupValidator.CollectProblems(
            BuildConfig(("Geocoder:BaseUrl", "http://example.com")),
            "Development");
        Assert.Contains(problems, p => p.Contains("Geocoder:BaseUrl", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Maps_MissingPlaceholders_Refuse()
    {
        var problems = RemainingOptionsStartupValidator.CollectProblems(
            BuildConfig(("Maps:Street:UrlTemplate", "https://tiles.example.com/map.png")),
            "Development");
        Assert.Contains(problems, p => p.Contains("Maps:Street:UrlTemplate", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Demo_NonLoopbackBinding_Refuses()
    {
        var problems = RemainingOptionsStartupValidator.CollectProblems(
            BuildConfig(("Demo:Enabled", "true")),
            "Development",
            ["https://192.168.1.10:7080"]);
        Assert.Contains(problems, p => p.Contains("Demo:Enabled", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-082")]
    public void Demo_LoopbackBinding_AllowedInDevelopment()
    {
        var problems = RemainingOptionsStartupValidator.CollectProblems(
            BuildConfig(("Demo:Enabled", "true")),
            "Development",
            ["https://127.0.0.1:7080"]);
        Assert.Empty(problems);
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
