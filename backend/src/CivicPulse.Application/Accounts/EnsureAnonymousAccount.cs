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

    public EnsureAnonymousAccount(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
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
        catch (DbUpdateException exception) when (LooksLikeDuplicateKey(exception))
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

    private static bool LooksLikeDuplicateKey(DbUpdateException exception)
    {
        for (var current = (Exception?)exception; current is not null; current = current.InnerException)
        {
            var text = current.Message;
            if (text.Contains("1062", StringComparison.Ordinal)
                || text.Contains("Duplicate", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
