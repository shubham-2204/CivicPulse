using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Persistence;

/// <summary>
/// Application persistence port (TRD 6.5). EF Core is the unit of work.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Department> Departments { get; }

    DbSet<Category> Categories { get; }

    DbSet<User> Users { get; }

    DbSet<LoginSession> LoginSessions { get; }

    DbSet<Complaint> Complaints { get; }

    DbSet<ComplaintEvidence> ComplaintEvidence { get; }

    DbSet<EvidenceContent> EvidenceContents { get; }

    DbSet<ComplaintEvent> ComplaintEvents { get; }

    DbSet<AdministrationEvent> AdministrationEvents { get; }

    DbSet<ComplaintSupport> ComplaintSupports { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
