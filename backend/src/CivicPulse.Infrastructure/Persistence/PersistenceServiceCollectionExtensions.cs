using CivicPulse.Application.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.Infrastructure.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="CivicPulseDbContext"/> and persistence ports for MySQL.
    /// </summary>
    public static IServiceCollection AddCivicPulsePersistence(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);

        var normalized = string.IsNullOrWhiteSpace(connectionString)
            ? connectionString
            : MySqlConnectionNormalizer.Normalize(connectionString);

        services.AddSingleton<SessionTimeZoneInterceptor>();

        services.AddDbContext<CivicPulseDbContext>((provider, options) =>
        {
            options.UseMySQL(normalized);
            options.AddInterceptors(provider.GetRequiredService<SessionTimeZoneInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(static provider =>
            provider.GetRequiredService<CivicPulseDbContext>());
        services.AddScoped<ITransactionRunner, EfTransactionRunner>();
        services.AddScoped<IComplaintRowLock, MySqlRowLock>();

        return services;
    }
}
