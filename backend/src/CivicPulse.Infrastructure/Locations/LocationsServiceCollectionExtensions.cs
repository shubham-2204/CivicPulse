using CivicPulse.Application.Locations;
using CivicPulse.Infrastructure.Geocoding;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.Infrastructure.Locations;

public static class LocationsServiceCollectionExtensions
{
    public static IServiceCollection AddCivicPulseLocations(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IGazetteer, JsonGazetteer>();
        services.AddSingleton<IGeocoder, PhotonGeocoder>();
        return services;
    }
}
