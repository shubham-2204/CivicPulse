using CivicPulse.Application.Insights;
using CivicPulse.Application.Persistence;
using CivicPulse.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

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
                resolved = ReadDefaultConnectionString(provider);
            }

            var normalized = string.IsNullOrWhiteSpace(resolved)
                ? resolved
                : MySqlConnectionNormalizer.Normalize(resolved);

            options.UseMySQL(normalized);
            options.AddInterceptors(provider.GetRequiredService<SessionTimeZoneInterceptor>());
            options.AddInterceptors(provider.GetServices<SaveChangesInterceptor>().ToArray());
        });

        services.AddScoped<IApplicationDbContext>(static provider =>
            provider.GetRequiredService<CivicPulseDbContext>());
        services.AddScoped<ITransactionRunner, EfTransactionRunner>();
        services.AddScoped<IRowLock, MySqlRowLock>();
        services.TryAddSingleton<IDatabaseErrorClassifier, MySqlDatabaseErrorClassifier>();
        services.AddSingleton<IComplaintTextSearch, EfComplaintTextSearch>();
        services.AddScoped<IClosedComplaintAggregates, EfClosedComplaintAggregates>();

        return services;
    }

    internal static string ReadDefaultConnectionString(IServiceProvider provider) =>
        ReadConnectionStrings(provider).Default;

    internal static string? ReadMigrationConnectionString(IServiceProvider provider) =>
        ReadConnectionStrings(provider).Migration;

    private static ConnectionStringsOptions ReadConnectionStrings(IServiceProvider provider)
    {
        var configuration = provider.GetService<IConfiguration>();
        if (configuration is not null)
        {
            var bound = new ConnectionStringsOptions();
            configuration.GetSection(ConnectionStringsOptions.SectionName).Bind(bound);
            return bound;
        }

        return provider.GetRequiredService<IOptions<ConnectionStringsOptions>>().Value;
    }
}
