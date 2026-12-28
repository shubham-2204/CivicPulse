namespace CivicPulse.Domain.Enums;

public enum AdministrationEventCode
{
    OfficerCreated,
    OfficerEnabled,
    OfficerDisabled,
}

public static class AdministrationEventCodeLiteral
{
    private static readonly StoredLiteralMap<AdministrationEventCode> _map = new(
    [
        (AdministrationEventCode.OfficerCreated, "OFFICER_CREATED"),
        (AdministrationEventCode.OfficerEnabled, "OFFICER_ENABLED"),
        (AdministrationEventCode.OfficerDisabled, "OFFICER_DISABLED"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(AdministrationEventCode code) => _map.ToLiteral(code);

    public static AdministrationEventCode FromLiteral(string literal) => _map.FromLiteral(literal);
}
