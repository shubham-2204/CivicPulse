namespace CivicPulse.Domain;

/// <summary>Fixed anonymous system account identity.</summary>
public static class AnonymousAccount
{
    public const string Email = "anonymous@civicpulse.invalid";
    public const string DisplayName = "Anonymous citizen";
    public const string UnusablePasswordHash = "!";
}
