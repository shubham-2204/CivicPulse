using System.Net;
using System.Text.Json;
using CivicPulse.IntegrationTests.Contracts;
using CivicPulse.IntegrationTests.Persistence;

namespace CivicPulse.IntegrationTests.Api;

[Collection("civicpulse-db")]
public sealed class CatalogueEndpointTests
{
    private readonly DatabaseFixture _fixture;

    public CatalogueEndpointTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-104")]
    [Trait("Req", "API-07")]
    public async Task Get_catalogue_returns_seeded_rows_and_cache_header()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/catalogue", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("public, max-age=300", response.Headers.CacheControl?.ToString());

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        await GoldenJson.AssertMatchesAsync("catalogue.get.json", json, TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(json);
        Assert.Equal(9, document.RootElement.GetProperty("departments").GetArrayLength());
        Assert.Equal(16, document.RootElement.GetProperty("categories").GetArrayLength());
    }
}
