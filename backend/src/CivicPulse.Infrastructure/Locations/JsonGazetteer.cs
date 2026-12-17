using System.Text.Json;
using CivicPulse.Application.Locations;
using CivicPulse.Domain;
using Microsoft.Extensions.Configuration;

namespace CivicPulse.Infrastructure.Locations;

/// <summary>
/// Loads <c>Locations:FilePath</c> once (TRD §16.1). Empty path → empty gazetteer (OI-05).
/// </summary>
public sealed class JsonGazetteer : IGazetteer
{
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public JsonGazetteer(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var path = configuration["Locations:FilePath"];
        if (string.IsNullOrWhiteSpace(path))
        {
            City = EmptyCity();
            Zones = [];
            Localities = [];
            return;
        }

        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                "Configuration setting 'Locations:FilePath' is missing or invalid.");
        }

        using var stream = File.OpenRead(path);
        var document = JsonSerializer.Deserialize<GazetteerDocument>(stream, _json)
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
            document.City?.ZoneRadiusMeters ?? Limits.ZoneRadiusMeters,
            document.City?.LocalityRadiusMeters ?? Limits.ReverseFallbackRadiusMeters);

        var zones = document.Zones
            .Select(z => new GazetteerZone(z.Code, z.NameEn, z.NameHi))
            .ToArray();

        var localities = document.Localities
            .Select(l => new GazetteerLocality(l.Code, l.NameEn, l.NameHi, l.ZoneCode, l.Lat, l.Lon))
            .ToArray();

        return (city, zones, localities);
    }

    private static GazetteerCity EmptyCity() =>
        new(
            CityDefaults.Name,
            CityDefaults.CentreLatitude,
            CityDefaults.CentreLongitude,
            Limits.ZoneRadiusMeters,
            Limits.ReverseFallbackRadiusMeters);

    public GazetteerCity City { get; }

    public IReadOnlyList<GazetteerZone> Zones { get; }

    public IReadOnlyList<GazetteerLocality> Localities { get; }
}
