namespace CivicPulse.Domain;

/// <summary>Fixed anonymous system account identity (TRD §12.5, TD-39).</summary>
public static class AnonymousAccount
{
    public const string Email = "anonymous@civicpulse.invalid";
    public const string DisplayName = "Anonymous citizen";
    public const string UnusablePasswordHash = "!";
}
