namespace CivicPulse.Domain;

/// <summary>Domain invariants for complaint text, duplicate radii and earth radius (TRD 6.3, PRD 9.18).</summary>
public static class DomainLimits
{
    public const int TitleMinLength = 5;
    public const int TitleMaxLength = 120;

    public const int DescriptionMinLength = 15;
    public const int DescriptionMaxLength = 2000;

    public const int AddressMinLength = 5;
    public const int AddressMaxLength = 250;

    public const int NoteMinLength = 5;
    public const int NoteMaxLength = 1000;

    public const int DuplicateSuggestionRadiusMeters = 250;
    public const int DuplicateLinkRadiusMeters = 150;

    public const int EarthRadiusMeters = 6_371_000;
}
