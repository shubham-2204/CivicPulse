using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace CivicPulse.IntegrationTests.Api;

/// <summary>The shipped Jaipur gazetteer through the real API and MySQL (API-08, API-13, API-15, API-17, API-09).</summary>
[Collection("civicpulse-db")]
public sealed class GazetteerApiTests
{
    private readonly DatabaseFixture _fixture;

    public GazetteerApiTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "API-08")]
    public async Task Zones_lists_twelve_populated_zones_with_hindi_names()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient();

        using var doc = await GetJsonAsync(client, "/api/v1/zones");
        var zones = doc.RootElement.GetProperty("zones").EnumerateArray().ToArray();
        Assert.Equal(12, zones.Length);
        Assert.Equal(116, zones.Sum(z => z.GetProperty("localityCount").GetInt32()));
        var walled = Assert.Single(zones, z => z.GetProperty("code").GetString() == "WALLED_CITY");
        Assert.Equal("परकोटा", walled.GetProperty("nameHi").GetString());
        Assert.Equal(22, walled.GetProperty("localityCount").GetInt32());
        Assert.InRange(walled.GetProperty("centre").GetProperty("lat").GetDouble(), 26.90, 26.94);
    }

    [Theory]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "API-13")]
    [InlineData("Malviya Nag", "malviya-nagar")]
    [InlineData("Johri", "johari-bazar")]
    [InlineData("Mansarowar", "mansarovar")]
    [InlineData("मानसरोवर", "mansarovar")]
    public async Task Locality_search_matches_names_aliases_and_hindi(string query, string expectedCode)
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(client, "gazetteer-search@example.com");

        using var doc = await GetJsonAsync(
            client, "/api/v1/locations/localities?q=" + Uri.EscapeDataString(query));
        var first = doc.RootElement.GetProperty("items")[0];
        Assert.Equal(expectedCode, first.GetProperty("code").GetString());
        Assert.EndsWith(", Jaipur", first.GetProperty("labelEn").GetString(), StringComparison.Ordinal);
        Assert.EndsWith(", जयपुर", first.GetProperty("labelHi").GetString(), StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(first.GetProperty("nameHi").GetString()));
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "API-13")]
    public async Task Locality_search_empty_short_unknown_and_too_long()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(client, "gazetteer-empty@example.com");

        foreach (var query in new[] { "", "M", "Zzqx Unknown" })
        {
            using var doc = await GetJsonAsync(
                client, "/api/v1/locations/localities?q=" + Uri.EscapeDataString(query));
            Assert.Equal(0, doc.RootElement.GetProperty("items").GetArrayLength());
        }

        using var tooLong = await client.GetAsync(
            "/api/v1/locations/localities?q=" + new string('a', 151), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "API-15")]
    [Trait("Req", "BR-LOC-07")]
    public async Task Reverse_lookup_falls_back_to_the_nearest_locality_when_the_geocoder_is_unreachable()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var baseFactory = _fixture.CreateApiFactory();
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?> { ["Geocoder:BaseUrl"] = "http://127.0.0.1:9" })));
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(client, "gazetteer-reverse@example.com");

        using var doc = await GetJsonAsync(client, "/api/v1/locations/reverse?lat=26.9239&lon=75.8267");
        Assert.Equal("NEAREST_LOCALITY", doc.RootElement.GetProperty("source").GetString());
        var nearest = doc.RootElement.GetProperty("nearestLocality");
        Assert.Contains("Walled City, Jaipur", nearest.GetProperty("labelEn").GetString(), StringComparison.Ordinal);
        Assert.Contains("परकोटा", nearest.GetProperty("labelHi").GetString(), StringComparison.Ordinal);

        using var far = await GetJsonAsync(client, "/api/v1/locations/reverse?lat=28.6139&lon=77.2090");
        Assert.Equal("NONE", far.RootElement.GetProperty("source").GetString());
    }

    [Fact]
    [Trait("Req", "IMP-105")]
    [Trait("Req", "API-17")]
    [Trait("Req", "BR-LOC-03")]
    public async Task Submitted_complaint_stores_the_zone_of_the_nearest_locality()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(client, "gazetteer-submit@example.com");

        var inWalledCity = await SubmitAtAsync(client, 26.9239, 75.8267);
        var inDelhi = await SubmitAtAsync(client, 28.6139, 77.2090);

        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        Assert.Equal(
            "WALLED_CITY",
            await db.Complaints.Where(c => c.Id == inWalledCity).Select(c => c.ZoneCode)
                .SingleAsync(TestContext.Current.CancellationToken));
        Assert.Equal(
            "OTHER",
            await db.Complaints.Where(c => c.Id == inDelhi).Select(c => c.ZoneCode)
                .SingleAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Req", "IMP-154")]
    [Trait("Req", "API-09")]
    public async Task Public_statistics_zone_count_follows_the_shipped_gazetteer()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient();

        using var doc = await GetJsonAsync(client, "/api/v1/public/statistics");
        Assert.Equal(12, doc.RootElement.GetProperty("zoneCount").GetInt32());
    }

    private static async Task<JsonDocument> GetJsonAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private static async Task<long> SubmitAtAsync(HttpClient client, double lat, double lon)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent("1"), "categoryId" },
            { new StringContent("Pothole near the market"), "title" },
            { new StringContent("Large pothole causing traffic delay here"), "description" },
            { new StringContent("Near the main market entrance"), "address" },
            { new StringContent(lat.ToString(CultureInfo.InvariantCulture)), "latitude" },
            { new StringContent(lon.ToString(CultureInfo.InvariantCulture)), "longitude" },
            { new StringContent("false"), "anonymous" },
        };
        var file = new ByteArrayContent(DrawJpeg());
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "photo", "photo.jpg");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/complaints") { Content = form };
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("id").GetInt64();
    }

    private static byte[] DrawJpeg()
    {
        using var bitmap = new SKBitmap(new SKImageInfo(64, 64, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.SteelBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return encoded!.ToArray();
    }
}
