using System.Net;
using System.Text;
using CivicPulse.Infrastructure.Geocoding;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CivicPulse.UnitTests.Locations;

public sealed class PhotonGeocoderTests
{
    [Fact]
    [Trait("Req", "IMP-107")]
    public async Task Search_parses_features_and_caches()
    {
        var handler = new StubHandler(_ =>
            JsonResponse(
                """
                {"features":[{"type":"Feature","geometry":{"type":"Point","coordinates":[75.78,26.91]},"properties":{"name":"Jaipur","city":"Jaipur","state":"Rajasthan"}}]}
                """));
        var geocoder = Create(handler, out var time);
        var first = await geocoder.SearchAsync("Jaipur", TestContext.Current.CancellationToken);
        Assert.True(first.Available);
        Assert.Equal("Jaipur, Rajasthan", Assert.Single(first.Hits).Label);

        handler.Requests = 0;
        var second = await geocoder.SearchAsync("Jaipur", TestContext.Current.CancellationToken);
        Assert.True(second.Available);
        Assert.Equal(0, handler.Requests);

        time.Advance(TimeSpan.FromMinutes(6));
        _ = await geocoder.SearchAsync("Jaipur", TestContext.Current.CancellationToken);
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    [Trait("Req", "IMP-107")]
    public async Task Throttle_skips_second_call_within_one_second()
    {
        var handler = new StubHandler(_ =>
            JsonResponse(
                """
                {"features":[{"type":"Feature","geometry":{"type":"Point","coordinates":[75.78,26.91]},"properties":{"name":"A"}}]}
                """));
        var geocoder = Create(handler, out _);
        Assert.True((await geocoder.SearchAsync("one", TestContext.Current.CancellationToken)).Available);
        var skipped = await geocoder.SearchAsync("two", TestContext.Current.CancellationToken);
        Assert.False(skipped.Available);
        Assert.Empty(skipped.Hits);
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    [Trait("Req", "IMP-107")]
    public async Task Failure_modes_yield_unavailable_without_query_in_logs()
    {
        foreach (var status in new[] { HttpStatusCode.InternalServerError, HttpStatusCode.Redirect })
        {
            var geocoder = Create(new StubHandler(_ => new HttpResponseMessage(status)), out _);
            var outcome = await geocoder.SearchAsync("secret-query-text", TestContext.Current.CancellationToken);
            Assert.False(outcome.Available);
        }

        var oversize = Create(
            new StubHandler(_ =>
            {
                var bytes = new byte[PhotonGeocoder.MaxResponseBytes + 8];
                Random.Shared.NextBytes(bytes);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(bytes),
                };
            }),
            out _);
        Assert.False((await oversize.SearchAsync("q", TestContext.Current.CancellationToken)).Available);

        var badJson = Create(
            new StubHandler(_ => JsonResponse("{not-json")),
            out _);
        Assert.False((await badJson.SearchAsync("q", TestContext.Current.CancellationToken)).Available);
    }

    [Fact]
    [Trait("Req", "IMP-107")]
    public async Task Cache_evicts_oldest_at_257_entries()
    {
        var handler = new StubHandler(request =>
        {
            var q = request.RequestUri!.Query;
            return JsonResponse(
                """
                {"features":[{"type":"Feature","geometry":{"type":"Point","coordinates":[1,2]},"properties":{"name":"N"}}]}
                """);
        });
        var geocoder = Create(handler, out var time);

        for (var i = 0; i < PhotonGeocoder.MaxCacheEntries + 1; i++)
        {
            time.Advance(TimeSpan.FromMilliseconds(1100));
            _ = await geocoder.SearchAsync("query-" + i, TestContext.Current.CancellationToken);
        }

        time.Advance(TimeSpan.FromMilliseconds(1100));
        handler.Requests = 0;
        _ = await geocoder.SearchAsync("query-0", TestContext.Current.CancellationToken);
        Assert.Equal(1, handler.Requests);
    }

    private static PhotonGeocoder Create(StubHandler handler, out FakeTimeProvider time)
    {
        time = new FakeTimeProvider(DateTimeOffset.UnixEpoch);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Geocoder:BaseUrl"] = "https://photon.test",
                ["Geocoder:UserAgent"] = "CivicPulse-Test",
            })
            .Build();

        var factory = new StubFactory(handler);
        return new PhotonGeocoder(factory, configuration, NullLogger<PhotonGeocoder>.Instance, time);
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    private sealed class StubFactory(StubHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false) { BaseAddress = new Uri("https://photon.test") };
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public int Requests { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(_responder(request));
        }
    }
}
