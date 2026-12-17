namespace CivicPulse.Application.Persistence;

/// <summary>
/// Application persistence port (TRD 6.5). EF Core is the unit of work.
/// DbSet members are added with the entity tasks; the model stays empty until then.
/// </summary>
public interface IApplicationDbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
