namespace CivicPulse.Domain.Enums;

public enum EvidencePurpose
{
    Original,
    Repair,
}

public static class EvidencePurposeLiteral
{
    private static readonly StoredLiteralMap<EvidencePurpose> _map = new(
    [
        (EvidencePurpose.Original, "ORIGINAL"),
        (EvidencePurpose.Repair, "REPAIR"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(EvidencePurpose purpose) => _map.ToLiteral(purpose);

    public static EvidencePurpose FromLiteral(string literal) => _map.FromLiteral(literal);
}
