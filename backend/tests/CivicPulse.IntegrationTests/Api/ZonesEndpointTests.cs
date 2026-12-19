using System.Net;
using System.Text.Json;
using CivicPulse.IntegrationTests.Persistence;

namespace CivicPulse.IntegrationTests.Api;

[Collection("civicpulse-db")]
public sealed class ZonesEndpointTests
{
    private readonly DatabaseFixture _fixture;

    public ZonesEndpointTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "API-08")]
    public async Task Get_zones_returns_other_and_cache_header()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/zones", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("public, max-age=300", response.Headers.CacheControl?.ToString());

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(12, document.RootElement.GetProperty("zones").GetArrayLength());
        Assert.Equal("OTHER", document.RootElement.GetProperty("other").GetProperty("code").GetString());
    }
}
