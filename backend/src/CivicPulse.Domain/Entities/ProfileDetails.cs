using CivicPulse.Domain.Enums;

namespace CivicPulse.Domain.Entities;

/// <summary>Editable profile fields (API-12). Email and role stay unchanged.</summary>
public sealed record ProfileDetails(
    string DisplayName,
    DateOnly? DateOfBirth,
    string? Phone,
    string? Address,
    string? City,
    string? PostalCode,
    string? Neighbourhood,
    Language Language,
    ThemePreference Theme,
    double? HomeLatitude,
    double? HomeLongitude);
