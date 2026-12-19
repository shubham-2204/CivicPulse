using Microsoft.Extensions.Configuration;

namespace CivicPulse.IntegrationTests.Persistence;

/// <summary>
/// Resolves the civicpulse_test runtime and migration connection strings (TRD 24.4, §33.7 DBO-06)
/// without logging secrets.
/// </summary>
public static class TestDatabase
{
    public static string? TryGetConnectionString()
    {
        var configuration = BuildConfiguration();
        var value = configuration["Tests:ConnectionString"]
            ?? configuration.GetConnectionString("Default");

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static string? TryGetMigrationConnectionString()
    {
        var configuration = BuildConfiguration();
        var value = configuration["Tests:MigrationConnectionString"]
            ?? configuration.GetConnectionString("Migration");

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static string RequireConnectionString()
    {
        var value = TryGetConnectionString();
        if (value is null)
        {
            throw new InvalidOperationException(
                "Set CIVICPULSE_Tests__ConnectionString or user-secrets Tests:ConnectionString "
                + "to a MySQL runtime connection for the civicpulse_test schema (TRD 24.4).");
        }

        return value;
    }

    public static string RequireMigrationConnectionString()
    {
        var value = TryGetMigrationConnectionString();
        if (value is null)
        {
            throw new InvalidOperationException(
                "Set CIVICPULSE_Tests__MigrationConnectionString or user-secrets Tests:MigrationConnectionString "
                + "to the civicpulse_migrator connection for the civicpulse_test schema (DBO-06).");
        }

        return value;
    }

    private static IConfigurationRoot BuildConfiguration() =>
        new ConfigurationBuilder()
            .AddEnvironmentVariables(prefix: "CIVICPULSE_")
            .AddUserSecrets(typeof(TestDatabase).Assembly, optional: true)
            .Build();
}
