using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CivicPulse.IntegrationTests.Contracts;

/// <summary>
/// Replaces values that change between runs (database ids, references, instants, trace ids)
/// with stable placeholders so golden snapshots compare only the response shape and the
/// deterministic values (TRD 27.5 / IMP-166).
/// </summary>
/// <remarks>
/// Ids are renumbered per kind in order of first appearance, so the same complaint keeps the
/// same placeholder across lists of one response. Catalogue ids under <c>category</c> and
/// <c>department</c> are seed data and are kept.
/// </remarks>
internal sealed partial class GoldenNormalizer
{
    internal const string FixedInstant = "2026-01-01T00:00:00Z";
    internal const string FixedTraceId = "TRACE-ID";

    private static readonly HashSet<string> _catalogueParents = new(StringComparer.Ordinal)
    {
        "category",
        "department",
    };

    private readonly Dictionary<(string Kind, string Value), long> _ids = [];
    private readonly Dictionary<string, long> _nextId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _references = new(StringComparer.Ordinal);

    public static string Normalize(string json)
    {
        var root = JsonNode.Parse(json) ?? throw new InvalidOperationException("JSON parsed to null.");
        var normalized = new GoldenNormalizer().Visit(root, parentKey: null, kind: "complaint");
        return normalized!.ToJsonString();
    }

    private JsonNode? Visit(JsonNode? node, string? parentKey, string kind)
    {
        switch (node)
        {
            case JsonObject obj:
                var result = new JsonObject();
                foreach (var (key, value) in obj)
                {
                    result[key] = VisitProperty(key, value, parentKey, kind);
                }

                return result;

            case JsonArray array:
                var items = new JsonArray();
                foreach (var item in array)
                {
                    items.Add(Visit(item, parentKey, kind));
                }

                return items;

            case JsonValue value when value.TryGetValue(out string? text) && IsInstant(text):
                return JsonValue.Create(FixedInstant);

            default:
                return node?.DeepClone();
        }
    }

    private JsonNode? VisitProperty(string key, JsonNode? value, string? parentKey, string kind)
    {
        if (value is null)
        {
            return null;
        }

        switch (key)
        {
            case "id" when parentKey is null || !_catalogueParents.Contains(parentKey):
                return JsonValue.Create(MapId(kind, value));
            case "complaintId":
                return JsonValue.Create(MapId("complaint", value));
            case "reference" when value is JsonValue:
                return JsonValue.Create(MapReference(value.GetValue<string>()));
            case "traceId":
                return JsonValue.Create(FixedTraceId);
            case "url" when value is JsonValue:
                return JsonValue.Create(NormalizeEvidenceUrl(value.GetValue<string>()));
            case "evidence":
            case "timeline":
            case "publicTimeline":
                return Visit(value, key, key);
            default:
                return Visit(value, key, kind);
        }
    }

    private long MapId(string kind, JsonNode value) => MapId(kind, value.ToJsonString());

    private long MapId(string kind, string raw)
    {
        if (_ids.TryGetValue((kind, raw), out var mapped))
        {
            return mapped;
        }

        mapped = _nextId.GetValueOrDefault(kind) + 1;
        _nextId[kind] = mapped;
        _ids[(kind, raw)] = mapped;
        return mapped;
    }

    private string MapReference(string reference)
    {
        if (!_references.TryGetValue(reference, out var mapped))
        {
            mapped = string.Create(CultureInfo.InvariantCulture, $"CP-REF-{_references.Count + 1}");
            _references[reference] = mapped;
        }

        return mapped;
    }

    private string NormalizeEvidenceUrl(string url)
    {
        var match = EvidenceUrl().Match(url);
        return match.Success
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"/api/v1/complaints/{MapId("complaint", match.Groups[1].Value)}/evidence/{MapId("evidence", match.Groups[2].Value)}")
            : url;
    }

    private static bool IsInstant(string? text) => text is not null && Instant().IsMatch(text);

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z$", RegexOptions.CultureInvariant)]
    private static partial Regex Instant();

    [GeneratedRegex(@"^/api/v1/complaints/(\d+)/evidence/(\d+)$", RegexOptions.CultureInvariant)]
    private static partial Regex EvidenceUrl();
}
