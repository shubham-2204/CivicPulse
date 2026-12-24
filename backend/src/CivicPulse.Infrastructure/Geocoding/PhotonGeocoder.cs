using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json;
using CivicPulse.Application.Locations;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace CivicPulse.Infrastructure.Geocoding;

/// <summary>
/// Photon geocoder with process-wide throttle, cache and SSRF controls (TRD §16.3, TD-24).
/// </summary>
public sealed partial class PhotonGeocoder : IGeocoder
{
    public const int MaxCacheEntries = 256;
    public const int MaxResponseBytes = 128 * 1024;
    public static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(1);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly GeocoderOptions _geocoder;
    private readonly ILogger<PhotonGeocoder> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly object _gate = new();
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.Ordinal);
    private DateTimeOffset _lastRequestAt;

    public PhotonGeocoder(
        IHttpClientFactory httpClientFactory,
        IOptions<GeocoderOptions> geocoder,
        ILogger<PhotonGeocoder> logger,
        TimeProvider timeProvider)
    {
        _httpClientFactory = httpClientFactory;
        ArgumentNullException.ThrowIfNull(geocoder);
        _geocoder = geocoder.Value;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task<GeocodeSearchOutcome> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var key = "s:" + NormalizeSearchKey(query);
        if (TryGetCache(key, out var cached) && cached.Search is not null)
        {
            return cached.Search;
        }

        if (!TryAcquireThrottle())
        {
            return new GeocodeSearchOutcome(Available: false, []);
        }

        try
        {
            var baseUrl = RequireBaseUrl();
            var url =
                $"{baseUrl.TrimEnd('/')}/api/?q={Uri.EscapeDataString(query)}"
                + $"&limit=8&lat={CityDefaults.CentreLatitude.ToString(CultureInfo.InvariantCulture)}"
                + $"&lon={CityDefaults.CentreLongitude.ToString(CultureInfo.InvariantCulture)}";

            using var document = await GetJsonAsync(url, cancellationToken);
            if (document is null)
            {
                return new GeocodeSearchOutcome(Available: false, []);
            }

            var hits = ParseSearchFeatures(document.RootElement);
            var outcome = new GeocodeSearchOutcome(Available: true, hits);
            StoreCache(key, new CacheEntry(outcome, Reverse: null, _timeProvider.GetUtcNow()));
            return outcome;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSearchFailed(_logger, exception);
            return new GeocodeSearchOutcome(Available: false, []);
        }
    }

    public async Task<GeocodeReverseOutcome> ReverseAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var key = "r:"
            + latitude.ToString("0.00000", CultureInfo.InvariantCulture)
            + ","
            + longitude.ToString("0.00000", CultureInfo.InvariantCulture);

        if (TryGetCache(key, out var cached) && cached.Reverse is not null)
        {
            return cached.Reverse;
        }

        if (!TryAcquireThrottle())
        {
            return new GeocodeReverseOutcome(Available: false, null, null, null);
        }

        try
        {
            var baseUrl = RequireBaseUrl();
            var url =
                $"{baseUrl.TrimEnd('/')}/reverse?lat={latitude.ToString(CultureInfo.InvariantCulture)}"
                + $"&lon={longitude.ToString(CultureInfo.InvariantCulture)}";

            using var document = await GetJsonAsync(url, cancellationToken);
            if (document is null)
            {
                return new GeocodeReverseOutcome(Available: false, null, null, null);
            }

            var outcome = ParseReverse(document.RootElement);
            if (outcome.Available)
            {
                StoreCache(key, new CacheEntry(Search: null, outcome, _timeProvider.GetUtcNow()));
            }

            return outcome;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogReverseFailed(_logger, exception);
            return new GeocodeReverseOutcome(Available: false, null, null, null);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Geocoder search failed.")]
    private static partial void LogSearchFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Geocoder reverse failed.")]
    private static partial void LogReverseFailed(ILogger logger, Exception exception);

    private async Task<JsonDocument?> GetJsonAsync(string url, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(nameof(PhotonGeocoder));
        using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode is >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var limited = new LimitedReadStream(stream, MaxResponseBytes);
        try
        {
            return await JsonDocument.ParseAsync(limited, cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private string RequireBaseUrl()
    {
        var baseUrl = _geocoder.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Geocoder:BaseUrl is missing.");
        }

        return baseUrl.Trim();
    }

    private bool TryAcquireThrottle()
    {
        lock (_gate)
        {
            var now = _timeProvider.GetUtcNow();
            if (_lastRequestAt != default && now - _lastRequestAt < MinInterval)
            {
                return false;
            }

            _lastRequestAt = now;
            return true;
        }
    }

    private bool TryGetCache(string key, out CacheEntry entry)
    {
        if (_cache.TryGetValue(key, out entry!)
            && _timeProvider.GetUtcNow() - entry.StoredAt <= CacheTtl)
        {
            return true;
        }

        entry = default!;
        return false;
    }

    private void StoreCache(string key, CacheEntry entry)
    {
        _cache[key] = entry;
        while (_cache.Count > MaxCacheEntries)
        {
            var oldest = _cache
                .OrderBy(pair => pair.Value.StoredAt)
                .Select(pair => pair.Key)
                .FirstOrDefault();
            if (oldest is null || !_cache.TryRemove(oldest, out _))
            {
                break;
            }
        }
    }

    private static string NormalizeSearchKey(string query)
    {
        var collapsed = string.Join(
            ' ',
            query.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed;
    }

    private static List<GeocodeHit> ParseSearchFeatures(JsonElement root)
    {
        if (!root.TryGetProperty("features", out var features) || features.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var hits = new List<GeocodeHit>();
        foreach (var feature in features.EnumerateArray())
        {
            if (!TryReadCoordinates(feature, out var lat, out var lon))
            {
                continue;
            }

            var label = BuildLabel(feature);
            if (string.IsNullOrWhiteSpace(label))
            {
                continue;
            }

            hits.Add(new GeocodeHit(label, lat, lon));
        }

        return hits;
    }

    private static GeocodeReverseOutcome ParseReverse(JsonElement root)
    {
        if (!root.TryGetProperty("features", out var features)
            || features.ValueKind != JsonValueKind.Array
            || features.GetArrayLength() == 0)
        {
            return new GeocodeReverseOutcome(Available: false, null, null, null);
        }

        var feature = features[0];
        if (!TryReadCoordinates(feature, out var lat, out var lon))
        {
            return new GeocodeReverseOutcome(Available: false, null, null, null);
        }

        var label = BuildLabel(feature);
        if (string.IsNullOrWhiteSpace(label))
        {
            return new GeocodeReverseOutcome(Available: false, null, null, null);
        }

        return new GeocodeReverseOutcome(Available: true, label, lat, lon);
    }

    private static bool TryReadCoordinates(JsonElement feature, out double lat, out double lon)
    {
        lat = 0;
        lon = 0;
        if (!feature.TryGetProperty("geometry", out var geometry)
            || !geometry.TryGetProperty("coordinates", out var coordinates)
            || coordinates.ValueKind != JsonValueKind.Array
            || coordinates.GetArrayLength() < 2)
        {
            return false;
        }

        if (!coordinates[0].TryGetDouble(out lon) || !coordinates[1].TryGetDouble(out lat))
        {
            return false;
        }

        return double.IsFinite(lat) && double.IsFinite(lon);
    }

    private static string BuildLabel(JsonElement feature)
    {
        if (!feature.TryGetProperty("properties", out var properties))
        {
            return string.Empty;
        }

        var parts = new List<string>();
        AddPart(parts, ReadString(properties, "name"));
        var street = ReadString(properties, "street");
        var house = ReadString(properties, "housenumber");
        if (!string.IsNullOrEmpty(street) || !string.IsNullOrEmpty(house))
        {
            parts.Add(string.Join(' ', new[] { house, street }.Where(s => !string.IsNullOrEmpty(s))));
        }

        AddPart(parts, ReadString(properties, "district"));
        AddPart(parts, ReadString(properties, "city"));
        AddPart(parts, ReadString(properties, "state"));

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var unique = new List<string>();
        foreach (var part in parts)
        {
            if (seen.Add(part))
            {
                unique.Add(part);
            }
        }

        return string.Join(", ", unique);
    }

    private static void AddPart(List<string> parts, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add(value.Trim());
        }
    }

    private static string? ReadString(JsonElement properties, string name) =>
        properties.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private sealed record CacheEntry(
        GeocodeSearchOutcome? Search,
        GeocodeReverseOutcome? Reverse,
        DateTimeOffset StoredAt);

    private sealed class LimitedReadStream : Stream
    {
        private readonly Stream _inner;
        private readonly int _maxBytes;
        private int _read;

        public LimitedReadStream(Stream inner, int maxBytes)
        {
            _inner = inner;
            _maxBytes = maxBytes;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_read >= _maxBytes)
            {
                throw new InvalidOperationException("Geocoder response exceeded size cap.");
            }

            var allowed = Math.Min(count, _maxBytes - _read);
            var n = _inner.Read(buffer, offset, allowed);
            _read += n;
            if (_read >= _maxBytes && _inner.ReadByte() >= 0)
            {
                throw new InvalidOperationException("Geocoder response exceeded size cap.");
            }

            return n;
        }

        public override Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            if (_read >= _maxBytes)
            {
                throw new InvalidOperationException("Geocoder response exceeded size cap.");
            }

            var allowed = Math.Min(buffer.Length, _maxBytes - _read);
            var n = await _inner.ReadAsync(buffer[..allowed], cancellationToken);
            _read += n;
            if (_read >= _maxBytes)
            {
                var extra = new byte[1];
                if (await _inner.ReadAsync(extra, cancellationToken) > 0)
                {
                    throw new InvalidOperationException("Geocoder response exceeded size cap.");
                }
            }

            return n;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
