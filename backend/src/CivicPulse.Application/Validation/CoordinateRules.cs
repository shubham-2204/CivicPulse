namespace CivicPulse.Application.Validation;

/// <summary>Finite WGS-84 latitude and longitude bounds.</summary>
public static class CoordinateRules
{
    public static bool IsValid(double? latitude, double? longitude) =>
        latitude is not null
        && longitude is not null
        && IsValid(latitude.Value, longitude.Value);

    public static bool IsValid(double latitude, double longitude) =>
        double.IsFinite(latitude)
        && double.IsFinite(longitude)
        && latitude is >= -90 and <= 90
        && longitude is >= -180 and <= 180;
}
