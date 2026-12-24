using CivicPulse.Application.Locations;
using CivicPulse.Domain;

namespace CivicPulse.Infrastructure.Locations;

/// <summary>
/// Start-up / load validation: unique codes, every zoneCode exists, finite coordinates, non-empty names,
/// non-blank aliases, a known coordinate quality, and no folded name or alias shared by two localities.
/// </summary>
public static class GazetteerValidator
{
    public const int AliasMaxLength = 100;

    public static void ValidateOrThrow(GazetteerDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (!TryValidate(document, out var reason))
        {
            throw new InvalidOperationException(
                "Configuration setting 'Locations:FilePath' is missing or invalid."
                + (reason is null ? string.Empty : " " + reason));
        }
    }

    public static bool TryValidate(GazetteerDocument document, out string? reason)
    {
        reason = null;
        if (document.Zones is null || document.Localities is null)
        {
            reason = "zones and localities are required.";
            return false;
        }

        if (!TryCollectZones(document.Zones, out var zoneCodes, out reason))
        {
            return false;
        }

        return TryValidateLocalities(document.Localities, zoneCodes, out reason);
    }

    public static bool TryParseQuality(string? value, out CoordinateQuality quality)
    {
        quality = value switch
        {
            null => CoordinateQuality.Unspecified,
            "CROSS_CHECKED" => CoordinateQuality.CrossChecked,
            "SOURCED" => CoordinateQuality.Sourced,
            "APPROXIMATE" => CoordinateQuality.Approximate,
            "INFERRED" => CoordinateQuality.Inferred,
            _ => (CoordinateQuality)(-1),
        };
        return Enum.IsDefined(quality);
    }

    private static bool TryCollectZones(
        IEnumerable<GazetteerZoneDto> zones,
        out HashSet<string> zoneCodes,
        out string? reason)
    {
        zoneCodes = new HashSet<string>(StringComparer.Ordinal);
        reason = null;

        foreach (var zone in zones)
        {
            if (string.IsNullOrWhiteSpace(zone.Code)
                || string.IsNullOrWhiteSpace(zone.NameEn)
                || string.IsNullOrWhiteSpace(zone.NameHi))
            {
                reason = "zone codes and names must be non-empty.";
                return false;
            }

            if (!zoneCodes.Add(zone.Code))
            {
                reason = "zone codes must be unique.";
                return false;
            }
        }

        return true;
    }

    private static bool TryValidateLocalities(
        IEnumerable<GazetteerLocalityDto> localities,
        HashSet<string> zoneCodes,
        out string? reason)
    {
        reason = null;
        var localityCodes = new HashSet<string>(StringComparer.Ordinal);
        var foldedNames = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var locality in localities)
        {
            if (string.IsNullOrWhiteSpace(locality.Code)
                || string.IsNullOrWhiteSpace(locality.NameEn)
                || string.IsNullOrWhiteSpace(locality.NameHi)
                || string.IsNullOrWhiteSpace(locality.ZoneCode))
            {
                reason = "locality codes, names and zoneCode must be non-empty.";
                return false;
            }

            if (!localityCodes.Add(locality.Code))
            {
                reason = "locality codes must be unique.";
                return false;
            }

            if (!zoneCodes.Contains(locality.ZoneCode))
            {
                reason = "every locality zoneCode must exist.";
                return false;
            }

            if (!IsFiniteCoordinate(locality.Lat, locality.Lon))
            {
                reason = "locality coordinates must be finite WGS-84 values.";
                return false;
            }

            if (!TryParseQuality(locality.CoordinateQuality, out _))
            {
                reason = "locality coordinateQuality must be CROSS_CHECKED, SOURCED, APPROXIMATE or INFERRED.";
                return false;
            }

            if (!TryClaimNames(locality, foldedNames, out reason))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryClaimNames(
        GazetteerLocalityDto locality,
        Dictionary<string, string> foldedNames,
        out string? reason)
    {
        reason = null;
        var aliases = locality.Aliases ?? [];
        foreach (var alias in aliases)
        {
            if (string.IsNullOrWhiteSpace(alias) || alias.Length > AliasMaxLength)
            {
                reason = "locality aliases must be non-empty and at most 100 characters.";
                return false;
            }
        }

        foreach (var name in aliases.Prepend(locality.NameEn))
        {
            var folded = SearchTextNormalizer.Normalize(name);
            if (folded.Length == 0)
            {
                continue;
            }

            if (foldedNames.TryGetValue(folded, out var owner)
                && !string.Equals(owner, locality.Code, StringComparison.Ordinal))
            {
                reason = "a locality name or alias is used by more than one locality.";
                return false;
            }

            foldedNames[folded] = locality.Code;
        }

        return true;
    }

    private static bool IsFiniteCoordinate(double lat, double lon) =>
        double.IsFinite(lat)
        && double.IsFinite(lon)
        && lat is >= -90 and <= 90
        && lon is >= -180 and <= 180;
}
