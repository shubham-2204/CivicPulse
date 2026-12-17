namespace CivicPulse.Domain;

/// <summary>Every numeric limit used by the product, in one place (TRD 6.3, PRD 9.18).</summary>
public static class Limits
{
    public const int TitleMinLength = 5;
    public const int TitleMaxLength = 120;

    public const int DescriptionMinLength = 15;
    public const int DescriptionMaxLength = 2000;

    public const int AddressMinLength = 5;
    public const int AddressMaxLength = 250;

    public const int NoteMinLength = 5;
    public const int NoteMaxLength = 1000;

    public const int PageSize = 10;
    public const int PageMax = 10_000;

    public const int CsvMaxRows = 1000;
    public const int CommunityWindow = 1000;
    public const int CommunityIssuesMax = 200;
    public const int OpenWorkMax = 5000;

    // TA-01: "5 MB" means 5 MiB.
    public const int PhotoMaxBytes = 5 * 1024 * 1024;
    public const int PhotoMaxSidePixels = 5000;
    public const int PhotoMaxTotalPixels = 12_000_000;

    public const int RadiusKmMin = 1;
    public const int RadiusKmMax = 50;
    public const int RadiusKmDefault = 5;

    public const int DuplicateSuggestionRadiusMeters = 250;
    public const int DuplicateLinkRadiusMeters = 150;

    public const int SessionMinutes = 30;

    public const int PasswordMinLength = 10;
    public const int PasswordMaxLength = 72;
    public const int PasswordMaxUtf8Bytes = 72;

    public const int ZoneRadiusMeters = 4500;
    public const int ReverseFallbackRadiusMeters = 2000;
    public const int EarthRadiusMeters = 6_371_000;

    /// <summary>API-13 / API-14 query upper bound (TA-06).</summary>
    public const int LocationQueryMaxLength = 150;

    /// <summary>API-13: fewer folded characters → empty list (TA-06).</summary>
    public const int LocalitySearchMinFoldedLength = 2;

    /// <summary>API-14: fewer characters → empty list, no external call.</summary>
    public const int AddressSearchMinLength = 3;

    public const int LocalitySearchMaxResults = 5;
    public const int AddressSearchLocalMax = 5;
    public const int AddressSearchTotalMax = 8;
    public const int AddressSearchDedupeMetres = 50;
}
