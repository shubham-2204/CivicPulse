using System.Globalization;
using System.Text.Json.Serialization;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.Application.Community;

/// <summary>Resolved community area for API-34 and API-35 (BR-COM-05, EC-54).</summary>
/// <remarks>Serialized as <c>area:{ lat, lon, radiusKm, source }</c> (TRD 9.10).</remarks>
public sealed record CommunityArea(
    [property: JsonPropertyName("lat")] double? Latitude,
    [property: JsonPropertyName("lon")] double? Longitude,
    int RadiusKm,
    string Source)
{
    public const string Request = "REQUEST";
    public const string Home = "HOME";
    public const string City = "CITY";

    public const int RadiusKmMin = 1;
    public const int RadiusKmMax = 50;
    public const int RadiusKmDefault = 5;

    [JsonIgnore]
    public bool HasCentre => Latitude is not null && Longitude is not null;
}

/// <summary>Parses and resolves the community area (request, then home, then city).</summary>
public static class CommunityAreaResolver
{
    public static CommunityArea Resolve(
        string? latText,
        string? lonText,
        string? radiusText,
        double? homeLatitude,
        double? homeLongitude)
    {
        var latMissing = string.IsNullOrWhiteSpace(latText);
        var lonMissing = string.IsNullOrWhiteSpace(lonText);
        if (latMissing != lonMissing)
        {
            throw new ValidationException(ErrorCodes.AreaInvalid);
        }

        var radiusKm = ParseRadius(radiusText);

        if (!latMissing)
        {
            if (!TryParseCoordinate(latText, out var lat)
                || !TryParseCoordinate(lonText, out var lon)
                || !IsValidLatitude(lat)
                || !IsValidLongitude(lon))
            {
                throw new ValidationException(ErrorCodes.AreaInvalid);
            }

            return new CommunityArea(lat, lon, radiusKm, CommunityArea.Request);
        }

        if (homeLatitude is double homeLat && homeLongitude is double homeLon)
        {
            if (!IsValidLatitude(homeLat) || !IsValidLongitude(homeLon))
            {
                throw new ValidationException(ErrorCodes.AreaInvalid);
            }

            return new CommunityArea(homeLat, homeLon, radiusKm, CommunityArea.Home);
        }

        return new CommunityArea(null, null, radiusKm, CommunityArea.City);
    }

    private static int ParseRadius(string? radiusText)
    {
        if (string.IsNullOrWhiteSpace(radiusText))
        {
            return CommunityArea.RadiusKmDefault;
        }

        if (!int.TryParse(radiusText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var radius)
            || radius < CommunityArea.RadiusKmMin
            || radius > CommunityArea.RadiusKmMax)
        {
            throw new ValidationException(ErrorCodes.AreaInvalid);
        }

        return radius;
    }

    private static bool TryParseCoordinate(string? text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && double.IsFinite(value);

    private static bool IsValidLatitude(double latitude) =>
        double.IsFinite(latitude) && latitude is >= -90 and <= 90;

    private static bool IsValidLongitude(double longitude) =>
        double.IsFinite(longitude) && longitude is >= -180 and <= 180;
}
