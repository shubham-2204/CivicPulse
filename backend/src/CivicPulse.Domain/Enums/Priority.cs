namespace CivicPulse.Domain.Enums;

/// <summary>Derived priority of an issue (BR-PRI-04). Never stored in the database.</summary>
public enum Priority
{
    Low,
    Medium,
    High,
}

public static class PriorityLiteral
{
    private static readonly StoredLiteralMap<Priority> _map = new(
    [
        (Priority.Low, "LOW"),
        (Priority.Medium, "MEDIUM"),
        (Priority.High, "HIGH"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(Priority priority) => _map.ToLiteral(priority);

    public static Priority FromLiteral(string literal) => _map.FromLiteral(literal);
}
