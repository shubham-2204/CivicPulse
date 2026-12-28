namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// Builds a MySQL LIKE pattern with ESCAPE '!' so %, _ and ! in the query stay literal.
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
