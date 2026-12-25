using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Accounts;

/// <summary>Post-sign-in landing paths by role.</summary>
public static class LandingPaths
{
    public const string Citizen = "/community";
    public const string Officer = "/officer/dashboard";
    public const string Administrator = "/admin/dashboard";

    public static string For(UserRole role) => role switch
    {
        UserRole.Citizen => Citizen,
        UserRole.Officer => Officer,
        UserRole.Administrator => Administrator,
        _ => Citizen,
    };
}
