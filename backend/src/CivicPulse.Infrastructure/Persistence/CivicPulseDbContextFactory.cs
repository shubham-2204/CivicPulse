using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for <c>dotnet ef</c> (local tool 10.0.16; TRD §33.7 DBO-06).
/// Uses the dedicated migration identity (<c>ConnectionStrings:Migration</c>) and never falls back
/// to the runtime <c>ConnectionStrings:Default</c> account.
/// </summary>
public sealed class CivicPulseDbContextFactory : IDesignTimeDbContextFactory<CivicPulseDbContext>
{
    // Must match <UserSecretsId> in CivicPulse.Api.csproj; Infrastructure cannot reference Api to read it.
    private const string ApiUserSecretsId = "civicpulse-api-7f3c9e2a-4b1d-4e8f-9c6a-2d5e8f1a0b3c";
    private const string OfflineDesignTimePlaceholder =
        "Server=127.0.0.1;Port=3306;Database=civicpulse;User ID=civicpulse_migrator;Password=design-time;CharSet=utf8mb4";

    public CivicPulseDbContext CreateDbContext(string[] args)
    {
        var connectionString = TryReadConnectionArg(args)
            ?? Environment.GetEnvironmentVariable("CIVICPULSE_ConnectionStrings__Migration")
            ?? TryReadMigrationUserSecret()
            ?? OfflineDesignTimePlaceholder;

        var options = new DbContextOptionsBuilder<CivicPulseDbContext>()
            .UseMySQL(MySqlConnectionNormalizer.Normalize(connectionString))
            .AddInterceptors(new SessionTimeZoneInterceptor())
            .Options;

        return new CivicPulseDbContext(options);
    }

    private static string? TryReadConnectionArg(string[]? args)
    {
        if (args is null)
        {
            return null;
        }

        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], "--connection", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(args[i + 1]))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static string? TryReadMigrationUserSecret()
    {
        var secretsPath = ResolveUserSecretsPath();
        if (secretsPath is null || !File.Exists(secretsPath))
        {
            return null;
        }

        using var stream = File.OpenRead(secretsPath);
        using var document = JsonDocument.Parse(stream);
        if (document.RootElement.TryGetProperty("ConnectionStrings:Migration", out var flat)
            && flat.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(flat.GetString()))
        {
            return flat.GetString();
        }

        if (document.RootElement.TryGetProperty("ConnectionStrings", out var section)
            && section.ValueKind == JsonValueKind.Object
            && section.TryGetProperty("Migration", out var nested)
            && nested.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(nested.GetString()))
        {
            return nested.GetString();
        }

        return null;
    }

    private static string? ResolveUserSecretsPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (!string.IsNullOrWhiteSpace(appData))
        {
            var windowsPath = Path.Combine(appData, "Microsoft", "UserSecrets", ApiUserSecretsId, "secrets.json");
            if (File.Exists(windowsPath))
            {
                return windowsPath;
            }
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrWhiteSpace(home)
            ? null
            : Path.Combine(home, ".microsoft", "usersecrets", ApiUserSecretsId, "secrets.json");
    }
}
