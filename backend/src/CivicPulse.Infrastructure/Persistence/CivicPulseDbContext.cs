using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>EF Core database context (TRD 6.5, 13.4).</summary>
public sealed class CivicPulseDbContext : DbContext, IApplicationDbContext
{
    public CivicPulseDbContext(DbContextOptions<CivicPulseDbContext> options)
        : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<User> Users => Set<User>();

    public DbSet<LoginSession> LoginSessions => Set<LoginSession>();

    public DbSet<Complaint> Complaints => Set<Complaint>();

    public DbSet<ComplaintEvidence> ComplaintEvidence => Set<ComplaintEvidence>();

    public DbSet<EvidenceContent> EvidenceContents => Set<EvidenceContent>();

    public DbSet<ComplaintEvent> ComplaintEvents => Set<ComplaintEvent>();

    public DbSet<AdministrationEvent> AdministrationEvents => Set<AdministrationEvent>();

    public DbSet<ComplaintSupport> ComplaintSupports => Set<ComplaintSupport>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder
            .Properties<DateTime>()
            .HaveConversion<UtcDateTimeValueConverter>()
            .HaveColumnType("datetime(6)");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CivicPulseDbContext).Assembly);
    }
}
