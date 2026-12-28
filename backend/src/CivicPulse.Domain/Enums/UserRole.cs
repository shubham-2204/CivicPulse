namespace CivicPulse.Domain.Enums;

public enum UserRole
{
    Citizen,
    Officer,
    Administrator,
}

public static class UserRoleLiteral
{
    private static readonly StoredLiteralMap<UserRole> _map = new(
    [
        (UserRole.Citizen, "CITIZEN"),
        (UserRole.Officer, "OFFICER"),
        (UserRole.Administrator, "ADMINISTRATOR"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(UserRole role) => _map.ToLiteral(role);

    public static UserRole FromLiteral(string literal) => _map.FromLiteral(literal);
}
