namespace CivicPulse.Domain.Enums;

/// <summary>Maps a closed value set to the exact strings stored in MySQL CHECK constraints (DB 14.4).</summary>
internal sealed class StoredLiteralMap<TEnum>
    where TEnum : struct, Enum
{
    private readonly Dictionary<TEnum, string> _toLiteral;
    private readonly Dictionary<string, TEnum> _fromLiteral;

    public StoredLiteralMap(IReadOnlyList<(TEnum Member, string Literal)> pairs)
    {
        _toLiteral = pairs.ToDictionary(pair => pair.Member, pair => pair.Literal);
        _fromLiteral = pairs.ToDictionary(pair => pair.Literal, pair => pair.Member, StringComparer.Ordinal);
        All = pairs.Select(pair => pair.Literal).ToList();
    }

    public IReadOnlyList<string> All { get; }

    public string ToLiteral(TEnum value) =>
        _toLiteral.TryGetValue(value, out var literal)
            ? literal
            : throw new ArgumentOutOfRangeException(nameof(value), value, "No stored literal is defined for this member.");

    public TEnum FromLiteral(string literal)
    {
        ArgumentException.ThrowIfNullOrEmpty(literal);
        return _fromLiteral.TryGetValue(literal, out var value)
            ? value
            : throw new ArgumentException($"Unknown stored literal '{literal}' for {typeof(TEnum).Name}.", nameof(literal));
    }
}
