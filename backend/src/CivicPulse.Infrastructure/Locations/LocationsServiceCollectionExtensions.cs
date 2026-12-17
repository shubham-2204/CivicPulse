using CivicPulse.Application.Locations;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.Infrastructure.Locations;

public static class LocationsServiceCollectionExtensions
{
    public static IServiceCollection AddCivicPulseLocations(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IGazetteer, JsonGazetteer>();
        services.AddSingleton<ZoneResolver>();
        return services;
    }
}
