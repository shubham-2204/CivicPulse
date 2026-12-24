using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Accounts;

/// <summary>Finds or inserts the fixed anonymous system account (TRD §12.5, TD-25).</summary>
public sealed class EnsureAnonymousAccount
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly IDatabaseErrorClassifier _errorClassifier;

    public EnsureAnonymousAccount(
        IApplicationDbContext db,
        TimeProvider timeProvider,
        IDatabaseErrorClassifier errorClassifier)
    {
        _db = db;
        _timeProvider = timeProvider;
        _errorClassifier = errorClassifier;
    }

    public async Task<User> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var existing = await FindAsync(cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var created = User.CreateAnonymous(_timeProvider.GetUtcNow().UtcDateTime);
        _db.Users.Add(created);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return created;
        }
        catch (DbUpdateException exception)
            when (_errorClassifier.IsUniqueConstraintViolation(exception, UniqueConstraints.UserEmail))
        {
            _db.Users.Remove(created);
            var raced = await FindAsync(cancellationToken);
            if (raced is null)
            {
                throw;
            }

            return raced;
        }
    }

    private Task<User?> FindAsync(CancellationToken cancellationToken) =>
        _db.Users.SingleOrDefaultAsync(
            user => user.Email == AnonymousAccount.Email,
            cancellationToken);
}
