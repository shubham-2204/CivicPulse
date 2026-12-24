using System.Text.Json;
using CivicPulse.Application.Locations;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace CivicPulse.Infrastructure.Locations;

/// <summary>
/// Loads <c>Locations:FilePath</c> once (TRD §16.1). Empty path → empty gazetteer.
/// </summary>
public sealed class JsonGazetteer : IGazetteer
{
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public JsonGazetteer(IOptions<LocationsOptions> locations)
    {
        ArgumentNullException.ThrowIfNull(locations);
        var configured = locations.Value.FilePath;
        if (string.IsNullOrWhiteSpace(configured))
        {
            City = EmptyCity();
            Zones = [];
            Localities = [];
            return;
        }

        var document = Read(GazetteerFilePath.Resolve(configured))
            ?? throw new InvalidOperationException(
                "Configuration setting 'Locations:FilePath' is missing or invalid.");

        (City, Zones, Localities) = Materialize(document);
    }

    /// <summary>Test/helper constructor with an already-validated document.</summary>
    public JsonGazetteer(GazetteerDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        (City, Zones, Localities) = Materialize(document);
    }

    /// <summary>Reads the file; <see langword="null"/> when it is missing or is not a gazetteer document.</summary>
    public static GazetteerDocument? Read(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<GazetteerDocument>(stream, _json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static (
        GazetteerCity City,
        IReadOnlyList<GazetteerZone> Zones,
        IReadOnlyList<GazetteerLocality> Localities) Materialize(GazetteerDocument document)
    {
        GazetteerValidator.ValidateOrThrow(document);

        var city = new GazetteerCity(
            document.City?.Name ?? CityDefaults.Name,
            document.City?.Centre?.Lat ?? CityDefaults.CentreLatitude,
            document.City?.Centre?.Lon ?? CityDefaults.CentreLongitude,
            document.City?.ZoneRadiusMeters ?? ZoneResolver.ZoneRadiusMeters,
            document.City?.LocalityRadiusMeters ?? ReverseGeocode.FallbackRadiusMeters,
            document.City?.NameHi ?? CityDefaults.NameHi);

        var zones = document.Zones
            .Select(z => new GazetteerZone(z.Code, z.NameEn, z.NameHi))
            .ToArray();

        var localities = document.Localities.Select(ToLocality).ToArray();

        return (city, zones, localities);
    }

    private static GazetteerLocality ToLocality(GazetteerLocalityDto dto)
    {
        var quality = GazetteerValidator.TryParseQuality(dto.CoordinateQuality, out var parsed)
            ? parsed
            : CoordinateQuality.Unspecified;
        return new GazetteerLocality(
            dto.Code,
            dto.NameEn,
            dto.NameHi,
            dto.ZoneCode,
            dto.Lat,
            dto.Lon,
            dto.Aliases?.ToArray() ?? [],
            quality);
    }

    private static GazetteerCity EmptyCity() =>
        new(
            CityDefaults.Name,
            CityDefaults.CentreLatitude,
            CityDefaults.CentreLongitude,
            ZoneResolver.ZoneRadiusMeters,
            ReverseGeocode.FallbackRadiusMeters,
            CityDefaults.NameHi);

    public GazetteerCity City { get; }

    public IReadOnlyList<GazetteerZone> Zones { get; }

    public IReadOnlyList<GazetteerLocality> Localities { get; }
}
