using System.Text.RegularExpressions;
using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Validation;

/// <summary>API-12 profile field rules (TRD §9.5, §22.2).</summary>
public static partial class ProfileValidator
{
    public static IReadOnlyDictionary<string, string[]> Validate(
        string? displayName,
        DateOnly? dateOfBirth,
        string? phone,
        string? address,
        string? city,
        string? postalCode,
        string? neighbourhood,
        string? language,
        string? theme,
        double? homeLatitude,
        double? homeLongitude,
        DateOnly todayUtc)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        AddDisplayName(errors, displayName);
        AddDateOfBirth(errors, dateOfBirth, todayUtc);
        AddPhone(errors, phone);
        AddOptionalLength(errors, "address", address, 250);
        AddOptionalLength(errors, "city", city, 80);
        AddPostal(errors, postalCode);
        AddOptionalLength(errors, "neighbourhood", neighbourhood, 100);
        AddLanguageTheme(errors, language, theme);
        AddHomeCoordinates(errors, homeLatitude, homeLongitude);
        return errors;
    }

    private static void AddDisplayName(Dictionary<string, string[]> errors, string? displayName)
    {
        var name = displayName?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            errors["displayName"] = ["REQUIRED"];
        }
        else if (name.Length > 80)
        {
            errors["displayName"] = ["TOO_LONG"];
        }
    }

    private static void AddDateOfBirth(
        Dictionary<string, string[]> errors,
        DateOnly? dateOfBirth,
        DateOnly todayUtc)
    {
        if (dateOfBirth is DateOnly dob && dob >= todayUtc)
        {
            errors["dateOfBirth"] = ["DATE_NOT_IN_PAST"];
        }
    }

    private static void AddPhone(Dictionary<string, string[]> errors, string? phone)
    {
        if (phone is null)
        {
            return;
        }

        var trimmed = phone.Trim();
        if (trimmed.Length > 0 && !IsValidPhone(trimmed))
        {
            errors["phone"] = ["INVALID_PHONE"];
        }
    }

    private static void AddOptionalLength(
        Dictionary<string, string[]> errors,
        string field,
        string? value,
        int max)
    {
        if (value is not null && value.Trim().Length > max)
        {
            errors[field] = ["TOO_LONG"];
        }
    }

    private static void AddPostal(Dictionary<string, string[]> errors, string? postalCode)
    {
        if (postalCode is null)
        {
            return;
        }

        var postal = postalCode.Trim();
        if (postal.Length > 0 && (postal.Length > 16 || !PostalCodePattern().IsMatch(postal)))
        {
            errors["postalCode"] = ["INVALID_POSTAL_CODE"];
        }
    }

    private static void AddLanguageTheme(
        Dictionary<string, string[]> errors,
        string? language,
        string? theme)
    {
        if (string.IsNullOrWhiteSpace(language) || !LanguageLiteral.All.Contains(language))
        {
            errors["language"] = ["INVALID_LANGUAGE"];
        }

        if (string.IsNullOrWhiteSpace(theme) || !ThemePreferenceLiteral.All.Contains(theme))
        {
            errors["theme"] = ["INVALID_THEME"];
        }
    }

    private static void AddHomeCoordinates(
        Dictionary<string, string[]> errors,
        double? homeLatitude,
        double? homeLongitude)
    {
        var hasLat = homeLatitude is not null;
        var hasLon = homeLongitude is not null;
        if (hasLat != hasLon)
        {
            errors["homeLatitude"] = ["HOME_LOCATION_PAIR"];
            errors["homeLongitude"] = ["HOME_LOCATION_PAIR"];
            return;
        }

        if (!hasLat)
        {
            return;
        }

        if (!IsValidCoordinate(homeLatitude!.Value, homeLongitude!.Value))
        {
            errors["homeLatitude"] = ["INVALID_COORDINATE"];
            errors["homeLongitude"] = ["INVALID_COORDINATE"];
        }
    }

    private static bool IsValidPhone(string phone) =>
        phone.Length is >= 7 and <= 24 && PhonePattern().IsMatch(phone);

    private static bool IsValidCoordinate(double lat, double lon) =>
        double.IsFinite(lat)
        && double.IsFinite(lon)
        && lat is >= -90 and <= 90
        && lon is >= -180 and <= 180;

    [GeneratedRegex(@"^[0-9A-Za-z][0-9A-Za-z \-]{0,15}$", RegexOptions.CultureInvariant)]
    private static partial Regex PostalCodePattern();

    [GeneratedRegex(@"^[0-9+\-() ]+$", RegexOptions.CultureInvariant)]
    private static partial Regex PhonePattern();
}
