using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>Design-time factory for <c>dotnet ef</c> (local tool 10.0.16).</summary>
public sealed class CivicPulseDbContextFactory : IDesignTimeDbContextFactory<CivicPulseDbContext>
{
    public CivicPulseDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("CIVICPULSE_ConnectionStrings__Default")
            ?? "Server=127.0.0.1;Port=3306;Database=civicpulse;User ID=civicpulse_app;Password=design-time;CharSet=utf8mb4";

        var options = new DbContextOptionsBuilder<CivicPulseDbContext>()
            .UseMySQL(MySqlConnectionNormalizer.Normalize(connectionString))
            .Options;

        return new CivicPulseDbContext(options);
    }
}
