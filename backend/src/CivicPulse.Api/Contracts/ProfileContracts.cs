namespace CivicPulse.Api.Contracts;

public sealed record UpdateProfileRequest(
    string? DisplayName,
    DateOnly? DateOfBirth,
    string? Phone,
    string? Address,
    string? City,
    string? PostalCode,
    string? Neighbourhood,
    string? Language,
    string? Theme,
    double? HomeLatitude,
    double? HomeLongitude);
