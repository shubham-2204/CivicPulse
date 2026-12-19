using System.Security.Cryptography;
using CivicPulse.Application.Persistence;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CivicPulse.IntegrationTests.Infrastructure;

/// <summary>
/// WebApplicationFactory for civicpulse_test (IMP-063): Testing env, random keys, FakeTimeProvider.
/// </summary>
public sealed class CivicPulseApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly FakeTimeProvider _timeProvider;
    private readonly bool _replacePersistence;

    public CivicPulseApiFactory()
    {
        _connectionString = TestDatabase.TryGetConnectionString()
            ?? "Server=127.0.0.1;Port=3306;Database=civicpulse_test;User ID=civicpulse_app;Password=unused;CharSet=utf8mb4";
        // Wall-clock based so Set-Cookie Expires is accepted by CookieContainer.
        _timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        _replacePersistence = false;
    }

    internal static CivicPulseApiFactory ForDatabase(string connectionString, FakeTimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(timeProvider);
        return new CivicPulseApiFactory(connectionString, timeProvider, replacePersistence: true);
    }

    private CivicPulseApiFactory(
        string connectionString,
        FakeTimeProvider timeProvider,
        bool replacePersistence)
    {
        _connectionString = connectionString;
        _timeProvider = timeProvider;
        _replacePersistence = replacePersistence;
    }

    public FakeTimeProvider TimeProvider => _timeProvider;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            var fingerprint = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            var session = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = _connectionString,
                    ["ConnectionStrings:Migration"] = string.Empty,
                    ["Security:FingerprintKey"] = fingerprint,
                    ["Security:SessionSigningKey"] = session,
                    ["Security:SessionMinutes"] = "30",
                    ["Security:CookieSecure"] = "false",
                });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_timeProvider);

            if (!_replacePersistence)
            {
                return;
            }

            services.RemoveAll<CivicPulseDbContext>();
            services.RemoveAll<DbContextOptions<CivicPulseDbContext>>();
            services.RemoveAll<IApplicationDbContext>();
            services.RemoveAll<ITransactionRunner>();
            services.RemoveAll<IComplaintRowLock>();
            services.AddCivicPulsePersistence(_connectionString);
        });
    }
}
