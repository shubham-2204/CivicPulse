namespace CivicPulse.Domain.Enums;

public enum NoteKind
{
    User,
    System,
}

public static class NoteKindLiteral
{
    private static readonly StoredLiteralMap<NoteKind> _map = new(
    [
        (NoteKind.User, "USER"),
        (NoteKind.System, "SYSTEM"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(NoteKind kind) => _map.ToLiteral(kind);

    public static NoteKind FromLiteral(string literal) => _map.FromLiteral(literal);
}
