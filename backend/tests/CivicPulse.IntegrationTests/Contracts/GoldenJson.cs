using System.Text.Json;
using System.Text.Json.Nodes;

namespace CivicPulse.IntegrationTests.Contracts;

/// <summary>
/// Reads and compares golden JSON snapshots under contracts/golden (TRD 27.5 / IMP-049).
/// </summary>
internal static class GoldenJson
{
    private static readonly JsonSerializerOptions _compareOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        WriteIndented = false,
    };

    private static readonly Lazy<string> _goldenDirectory = new(FindGoldenDirectory);

    public static string DirectoryPath => _goldenDirectory.Value;

    public static string PathFor(string snapshotName) =>
        Path.Combine(DirectoryPath, snapshotName.EndsWith(".json", StringComparison.Ordinal)
            ? snapshotName
            : snapshotName + ".json");

    public static async Task AssertMatchesAsync(
        string snapshotName,
        string actualJson,
        CancellationToken cancellationToken = default)
    {
        var path = PathFor(snapshotName);
        Assert.True(File.Exists(path), $"Golden snapshot missing: {path}");

        var expectedText = await File.ReadAllTextAsync(path, cancellationToken);
        var expected = ParseCanonical(expectedText);
        var actual = ParseCanonical(actualJson);

        Assert.True(
            JsonNode.DeepEquals(expected, actual),
            $"Response JSON does not match golden '{snapshotName}'.{Environment.NewLine}"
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
        var canonical = ParseCanonical(json)!.ToJsonString(_compareOptions) + "\n";
        await File.WriteAllTextAsync(path, canonical, cancellationToken);
    }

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
