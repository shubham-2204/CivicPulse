using Microsoft.Extensions.Configuration;

namespace CivicPulse.IntegrationTests.Persistence;

/// <summary>
/// Resolves the civicpulse_test connection string (TRD 24.4) without logging it.
/// </summary>
public static class TestDatabase
{
    public static string? TryGetConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .AddEnvironmentVariables(prefix: "CIVICPULSE_")
            .AddUserSecrets(typeof(TestDatabase).Assembly, optional: true)
            .Build();

        var value = configuration["Tests:ConnectionString"]
            ?? configuration.GetConnectionString("Default");

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static string RequireConnectionString()
    {
        var value = TryGetConnectionString();
        if (value is null)
        {
            throw new InvalidOperationException(
                "Set CIVICPULSE_Tests__ConnectionString or user-secrets Tests:ConnectionString "
                + "to a MySQL connection for the civicpulse_test schema (TRD 24.4).");
        }

        return value;
    }
}
