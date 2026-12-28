namespace CivicPulse.Domain.Enums;

public enum Language
{
    English,
    Hindi,
}

public static class LanguageLiteral
{
    private static readonly StoredLiteralMap<Language> _map = new(
    [
        (Language.English, "en"),
        (Language.Hindi, "hi"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(Language language) => _map.ToLiteral(language);

    public static Language FromLiteral(string literal) => _map.FromLiteral(literal);
}
