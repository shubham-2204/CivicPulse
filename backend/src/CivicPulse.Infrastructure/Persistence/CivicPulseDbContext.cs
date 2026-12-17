using CivicPulse.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>
/// EF Core database context (TRD 6.5, 13.4). Entity configurations arrive in later Phase 2 tasks.
/// </summary>
public sealed class CivicPulseDbContext : DbContext, IApplicationDbContext
{
    public CivicPulseDbContext(DbContextOptions<CivicPulseDbContext> options)
        : base(options)
    {
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder
            .Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>()
            .HaveColumnType("datetime(6)");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CivicPulseDbContext).Assembly);
    }
}
