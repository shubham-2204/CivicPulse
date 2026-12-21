using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CivicPulse.IntegrationTests.Contracts;

/// <summary>
/// Reads and compares golden JSON snapshots under contracts/golden (TRD 27.5 / IMP-049, IMP-166).
/// </summary>
/// <remarks>
/// Setting the environment variable <c>CIVICPULSE_UPDATE_GOLDEN=1</c> rewrites each asserted
/// snapshot from the live response instead of comparing. Use it only for a reviewed contract
/// change; the rewritten files must then be checked in code review.
/// </remarks>
internal static class GoldenJson
{
    internal const string UpdateVariable = "CIVICPULSE_UPDATE_GOLDEN";

    private static readonly JsonSerializerOptions _compareOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        WriteIndented = false,
    };

    private static readonly JsonSerializerOptions _writeOptions = new()
    {
        WriteIndented = true,
    };

    private static readonly Lazy<string> _goldenDirectory = new(FindGoldenDirectory);

    public static string DirectoryPath => _goldenDirectory.Value;

    private static bool UpdateRequested =>
        string.Equals(Environment.GetEnvironmentVariable(UpdateVariable), "1", StringComparison.Ordinal);

    public static string PathFor(string snapshotName) =>
        Path.Combine(DirectoryPath, snapshotName.EndsWith(".json", StringComparison.Ordinal)
            ? snapshotName
            : snapshotName + ".json");

    public static async Task AssertMatchesAsync(
        string snapshotName,
        string actualJson,
        CancellationToken cancellationToken = default)
    {
        if (UpdateRequested)
        {
            await WriteAsync(snapshotName, actualJson, cancellationToken);
            return;
        }

        var path = PathFor(snapshotName);
        Assert.True(File.Exists(path), $"Golden snapshot missing: {path}");

        var expectedText = await File.ReadAllTextAsync(path, cancellationToken);
        var expected = ParseCanonical(expectedText);
        var actual = ParseCanonical(actualJson);

        Assert.True(
            JsonNode.DeepEquals(expected, actual),
            $"Response JSON does not match golden '{snapshotName}'.{Environment.NewLine}"
            + $"First difference: {FindFirstDifference(expected, actual, "$")}{Environment.NewLine}"
            + $"Expected:{Environment.NewLine}{expected}{Environment.NewLine}"
            + $"Actual:{Environment.NewLine}{actual}");
    }

    public static async Task WriteAsync(
        string snapshotName,
        string json,
        CancellationToken cancellationToken = default)
    {
        var path = PathFor(snapshotName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var canonical = ParseCanonical(json)!.ToJsonString(_writeOptions).ReplaceLineEndings("\n") + "\n";
        await File.WriteAllTextAsync(path, canonical, cancellationToken);
    }

    internal static string FindFirstDifference(JsonNode? expected, JsonNode? actual, string path)
    {
        switch (expected, actual)
        {
            case (null, null):
                return "none";
            case (JsonObject e, JsonObject a):
                foreach (var key in e.Select(p => p.Key).Union(a.Select(p => p.Key), StringComparer.Ordinal))
                {
                    var childPath = $"{path}.{key}";
                    if (!e.ContainsKey(key))
                    {
                        return $"{childPath} is present in the response but not in the snapshot";
                    }

                    if (!a.ContainsKey(key))
                    {
                        return $"{childPath} is in the snapshot but missing from the response";
                    }

                    if (!JsonNode.DeepEquals(e[key], a[key]))
                    {
                        return FindFirstDifference(e[key], a[key], childPath);
                    }
                }

                return "none";
            case (JsonArray e, JsonArray a):
                if (e.Count != a.Count)
                {
                    return string.Create(
                        CultureInfo.InvariantCulture,
                        $"{path} has {a.Count} items, snapshot has {e.Count}");
                }

                for (var i = 0; i < e.Count; i++)
                {
                    if (!JsonNode.DeepEquals(e[i], a[i]))
                    {
                        return FindFirstDifference(e[i], a[i], string.Create(CultureInfo.InvariantCulture, $"{path}[{i}]"));
                    }
                }

                return "none";
            default:
                return $"{path}: expected {Describe(expected)}, actual {Describe(actual)}";
        }
    }

    private static string Describe(JsonNode? node) => node is null ? "null" : node.ToJsonString();

    private static JsonNode? ParseCanonical(string json)
    {
        var node = JsonNode.Parse(json)
            ?? throw new InvalidOperationException("JSON parsed to null.");
        // Re-serialize through JsonSerializer so property order is stable for DeepEquals callers
        // that compare string forms; DeepEquals itself is order-insensitive for objects.
        return JsonNode.Parse(node.ToJsonString(_compareOptions));
    }

    private static string FindGoldenDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "contracts", "golden");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(directory.FullName, "global.json")))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "contracts/golden was not found above the test output folder (looked for global.json).");
    }
}
