using CivicPulse.Application.Administration;
using CivicPulse.Application.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CivicPulse.Infrastructure.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="CivicPulseDbContext"/> and persistence ports for MySQL.
    /// When <paramref name="connectionString"/> is null or blank, the connection is read from
    /// <c>ConnectionStrings:Default</c> at resolve time (so WebApplicationFactory config wins).
    /// </summary>
    public static IServiceCollection AddCivicPulsePersistence(
        this IServiceCollection services,
        string? connectionString = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<SessionTimeZoneInterceptor>();

        services.AddDbContext<CivicPulseDbContext>((provider, options) =>
        {
            var resolved = connectionString;
            if (string.IsNullOrWhiteSpace(resolved))
            {
                resolved = provider.GetRequiredService<IConfiguration>().GetConnectionString("Default")
                    ?? string.Empty;
            }

            var normalized = string.IsNullOrWhiteSpace(resolved)
                ? resolved
                : MySqlConnectionNormalizer.Normalize(resolved);

            options.UseMySQL(normalized);
            options.AddInterceptors(provider.GetRequiredService<SessionTimeZoneInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(static provider =>
            provider.GetRequiredService<CivicPulseDbContext>());
        services.AddScoped<ITransactionRunner, EfTransactionRunner>();
        services.AddScoped<IComplaintRowLock, MySqlRowLock>();
        services.TryAddSingleton<IDatabaseErrorClassifier, MySqlDatabaseErrorClassifier>();
        services.AddSingleton<IComplaintTextSearch, EfComplaintTextSearch>();
        services.AddScoped<IClosedComplaintAggregates, EfClosedComplaintAggregates>();

        return services;
    }
}
