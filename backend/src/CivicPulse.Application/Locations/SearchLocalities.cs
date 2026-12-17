using CivicPulse.Domain;

namespace CivicPulse.Application.Locations;

/// <summary>API-13 gazetteer locality search (TRD §16.2).</summary>
public sealed class SearchLocalities
{
    private readonly IGazetteer _gazetteer;

    public SearchLocalities(IGazetteer gazetteer)
    {
        _gazetteer = gazetteer;
    }

    public LocalitySearchResult Execute(string? q)
    {
        var trimmed = q?.Trim() ?? string.Empty;
        if (trimmed.Length > Limits.LocationQueryMaxLength)
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]> { ["q"] = ["TOO_LONG"] });
        }

        var foldedQuery = Fold.Apply(trimmed);
        if (foldedQuery.Length < Limits.LocalitySearchMinFoldedLength)
        {
            return new LocalitySearchResult([]);
        }

        var cityName = _gazetteer.City.Name;
        var zoneByCode = _gazetteer.Zones.ToDictionary(z => z.Code, StringComparer.Ordinal);

        var ranked = _gazetteer.Localities
            .Select(locality =>
            {
                zoneByCode.TryGetValue(locality.ZoneCode, out var zone);
                var foldedEn = Fold.Apply(locality.NameEn);
                var foldedHi = Fold.Apply(locality.NameHi);
                var foldedZoneEn = Fold.Apply(zone?.NameEn);
                var foldedZoneHi = Fold.Apply(zone?.NameHi);
                var rank = Rank(foldedQuery, foldedEn, foldedHi, foldedZoneEn, foldedZoneHi);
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
                        $"{locality.NameEn}, {zoneNameEn}, {cityName}",
                        $"{locality.NameHi}, {zoneNameHi}, {cityName}",
                        locality.Lat,
                        locality.Lon),
                };
            })
            .Where(row => row is not null)
            .Select(row => row!)
            .OrderBy(row => row.Rank)
            .ThenBy(row => row.SortName, StringComparer.OrdinalIgnoreCase)
            .Take(Limits.LocalitySearchMaxResults)
            .Select(row => row.Item)
            .ToArray();

        return new LocalitySearchResult(ranked);
    }

    private static int? Rank(
        string foldedQuery,
        string foldedEn,
        string foldedHi,
        string foldedZoneEn,
        string foldedZoneHi)
    {
        if (foldedEn.StartsWith(foldedQuery, StringComparison.Ordinal)
            || foldedHi.StartsWith(foldedQuery, StringComparison.Ordinal))
        {
            return 1;
        }

        if (foldedEn.Contains(foldedQuery, StringComparison.Ordinal)
            || foldedHi.Contains(foldedQuery, StringComparison.Ordinal)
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
