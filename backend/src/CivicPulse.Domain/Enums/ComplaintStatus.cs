namespace CivicPulse.Domain.Enums;

public enum ComplaintStatus
{
    Reported,
    Assigned,
    InProgress,
    Resolved,
    Closed,
    Rejected,
}

public static class ComplaintStatusLiteral
{
    private static readonly StoredLiteralMap<ComplaintStatus> _map = new(
    [
        (ComplaintStatus.Reported, "REPORTED"),
        (ComplaintStatus.Assigned, "ASSIGNED"),
        (ComplaintStatus.InProgress, "IN_PROGRESS"),
        (ComplaintStatus.Resolved, "RESOLVED"),
        (ComplaintStatus.Closed, "CLOSED"),
        (ComplaintStatus.Rejected, "REJECTED"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(ComplaintStatus status) => _map.ToLiteral(status);

    public static ComplaintStatus FromLiteral(string literal) => _map.FromLiteral(literal);
}
