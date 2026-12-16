using CivicPulse.Api.Middleware;
using CivicPulse.IntegrationTests.Infrastructure;

namespace CivicPulse.IntegrationTests.Api;

public sealed class CorrelationIdTests : IClassFixture<CivicPulseApiFactory>
{
    private readonly HttpClient _client;

    public CorrelationIdTests(CivicPulseApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    [Trait("Req", "NFR-OBS-01")]
    public async Task Health_EchoesValidIncomingCorrelationId()
    {
        const string id = "test-corr-12345678";
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/health");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, id);

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.True(response.Headers.TryGetValues(CorrelationIdMiddleware.HeaderName, out var values));
        Assert.Equal(id, Assert.Single(values));
    }

    [Fact]
    [Trait("Req", "NFR-OBS-01")]
    public async Task Health_GeneratesCorrelationIdWhenMissing()
    {
        var response = await _client.GetAsync("/api/v1/health", TestContext.Current.CancellationToken);

        Assert.True(response.Headers.TryGetValues(CorrelationIdMiddleware.HeaderName, out var values));
        Assert.False(string.IsNullOrWhiteSpace(Assert.Single(values)));
    }
}
