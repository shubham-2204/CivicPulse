using CivicPulse.Application.Security;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.Infrastructure.Security;

public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddCivicPulseSecurity(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IReporterFingerprint, HmacReporterFingerprint>();
        services.AddSingleton<ISessionTokenService, JwtSessionTokenService>();

        return services;
    }
}
