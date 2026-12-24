namespace CivicPulse.Domain.Enums;

public enum ThemePreference
{
    Light,
    Dark,
    System,
}

public static class ThemePreferenceLiteral
{
    private static readonly StoredLiteralMap<ThemePreference> _map = new(
    [
        (ThemePreference.Light, "light"),
        (ThemePreference.Dark, "dark"),
        (ThemePreference.System, "system"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(ThemePreference theme) => _map.ToLiteral(theme);

    public static ThemePreference FromLiteral(string literal) => _map.FromLiteral(literal);
}
