namespace CivicPulse.Api.Security;

/// <summary>Named authorisation policies (TRD §10.3).</summary>
public static class AuthPolicies
{
    public const string Citizen = "Citizen";
    public const string Officer = "Officer";
    public const string Administrator = "Administrator";
    public const string AnyUser = "AnyUser";
}
