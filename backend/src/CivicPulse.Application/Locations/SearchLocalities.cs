using CivicPulse.Domain;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.Application.Locations;

/// <summary>Gazetteer locality search.</summary>
public sealed class SearchLocalities
{
    /// <summary>Upper bound on locality and address search query length.</summary>
    public const int QueryMaxLength = 150;

    /// <summary>Fewer folded characters than this yield an empty locality-search list.</summary>
    public const int MinFoldedLength = 2;

    public const int MaxResults = 5;

    private readonly IGazetteer _gazetteer;

    public SearchLocalities(IGazetteer gazetteer)
    {
        _gazetteer = gazetteer;
    }

    public LocalitySearchResult Execute(string? q)
    {
        var trimmed = q?.Trim() ?? string.Empty;
        if (trimmed.Length > QueryMaxLength)
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]> { ["q"] = ["TOO_LONG"] });
        }

        var foldedQuery = SearchTextNormalizer.Normalize(trimmed);
        if (foldedQuery.Length < MinFoldedLength)
        {
            return new LocalitySearchResult([]);
        }

        var city = _gazetteer.City;
        var zoneByCode = _gazetteer.Zones.ToDictionary(z => z.Code, StringComparer.Ordinal);

        var ranked = _gazetteer.Localities
            .Select(locality =>
            {
                zoneByCode.TryGetValue(locality.ZoneCode, out var zone);
                var foldedNames = locality.Aliases
                    .Select(SearchTextNormalizer.Normalize)
                    .Prepend(SearchTextNormalizer.Normalize(locality.NameHi))
                    .Prepend(SearchTextNormalizer.Normalize(locality.NameEn))
                    .ToArray();
                var foldedZoneEn = SearchTextNormalizer.Normalize(zone?.NameEn);
                var foldedZoneHi = SearchTextNormalizer.Normalize(zone?.NameHi);
                var rank = Rank(foldedQuery, foldedNames, foldedZoneEn, foldedZoneHi);
                if (rank is null)
                {
                    return null;
                }

                var zoneNameEn = zone?.NameEn ?? locality.ZoneCode;
                var zoneNameHi = zone?.NameHi ?? locality.ZoneCode;
                return new
                {
                    Rank = rank.Value,
                    SortName = locality.NameEn,
                    Item = new LocalitySearchItem(
                        locality.Code,
                        locality.NameEn,
                        locality.NameHi,
                        locality.ZoneCode,
                        LocalityLabel.Format(locality.NameEn, zoneNameEn, city.Name),
                        LocalityLabel.Format(locality.NameHi, zoneNameHi, city.NameHi),
                        locality.Lat,
                        locality.Lon),
                };
            })
            .Where(row => row is not null)
            .Select(row => row!)
            .OrderBy(row => row.Rank)
            .ThenBy(row => row.SortName, StringComparer.OrdinalIgnoreCase)
            .Take(MaxResults)
            .Select(row => row.Item)
            .ToArray();

        return new LocalitySearchResult(ranked);
    }

    /// <summary>Aliases count as locality names: an alternate spelling ranks like the primary name.</summary>
    private static int? Rank(
        string foldedQuery,
        string[] foldedNames,
        string foldedZoneEn,
        string foldedZoneHi)
    {
        if (foldedNames.Any(name => name.StartsWith(foldedQuery, StringComparison.Ordinal)))
        {
            return 1;
        }

        if (foldedNames.Any(name => name.Contains(foldedQuery, StringComparison.Ordinal))
            || foldedZoneEn.StartsWith(foldedQuery, StringComparison.Ordinal)
            || foldedZoneHi.StartsWith(foldedQuery, StringComparison.Ordinal))
        {
            return 2;
        }

        return null;
    }
}

public sealed record LocalitySearchResult(IReadOnlyList<LocalitySearchItem> Items);

public sealed record LocalitySearchItem(
    string Code,
    string NameEn,
    string NameHi,
    string ZoneCode,
    string LabelEn,
    string LabelHi,
    double Lat,
    double Lon);
