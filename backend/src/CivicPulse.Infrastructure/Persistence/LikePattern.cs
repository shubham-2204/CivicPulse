namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// Builds a MySQL LIKE pattern with ESCAPE '!' (TRD 17.3, BR-LST-03, TD-18).
/// First 120 UTF-16 code units; escape !, %, _; wrap with %.
/// </summary>
public static class LikePattern
{
    private const int MaxQueryLength = 120;

    public static string Contains(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var slice = text.Length <= MaxQueryLength ? text : text[..MaxQueryLength];
        var escaped = slice
            .Replace("!", "!!", StringComparison.Ordinal)
            .Replace("%", "!%", StringComparison.Ordinal)
            .Replace("_", "!_", StringComparison.Ordinal);
        return "%" + escaped + "%";
    }
}
