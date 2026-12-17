using CivicPulse.Application.Imaging;
using CivicPulse.Application.Locations;
using CivicPulse.Infrastructure.Geocoding;
using CivicPulse.Infrastructure.Imaging;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.Infrastructure.Locations;

public static class LocationsServiceCollectionExtensions
{
    public static IServiceCollection AddCivicPulseLocations(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IGazetteer, JsonGazetteer>();
        services.AddSingleton<ZoneResolver>();
        services.AddSingleton<ListZones>();
        services.AddSingleton<SearchLocalities>();
        services.AddScoped<SearchAddresses>();
        services.AddScoped<ReverseGeocode>();
        services.AddSingleton<IImageSanitizer, SkiaImageSanitizer>();
        services.AddSingleton<IGeocoder, PhotonGeocoder>();
        return services;
    }
}
