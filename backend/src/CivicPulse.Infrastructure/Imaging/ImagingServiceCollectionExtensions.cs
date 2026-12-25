using CivicPulse.Application.Imaging;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.Infrastructure.Imaging;

public static class ImagingServiceCollectionExtensions
{
    public static IServiceCollection AddCivicPulseImaging(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IImageSanitizer, SkiaImageSanitizer>();
        return services;
    }
}
