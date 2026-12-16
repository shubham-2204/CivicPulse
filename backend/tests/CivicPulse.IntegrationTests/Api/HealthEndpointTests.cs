using System.Net;
using System.Net.Http.Json;
using CivicPulse.IntegrationTests.Infrastructure;

namespace CivicPulse.IntegrationTests.Api;

public sealed class HealthEndpointTests : IClassFixture<CivicPulseApiFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(CivicPulseApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    [Trait("Req", "API-01")]
    public async Task GetHealth_Returns200Up_WithoutDatabase()
    {
        var response = await _client.GetAsync("/api/v1/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString() ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<HealthDto>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        Assert.Equal("UP", body.Status);
    }

    private sealed record HealthDto(string Status);
}
