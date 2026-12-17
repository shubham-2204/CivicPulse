using CivicPulse.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Accounts;

public sealed class SignOutSession
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public SignOutSession(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task ExecuteAsync(Guid? sessionId, CancellationToken cancellationToken = default)
    {
        if (sessionId is null || sessionId == Guid.Empty)
        {
            return;
        }

        var session = await _db.LoginSessions
            .SingleOrDefaultAsync(row => row.Id == sessionId.Value, cancellationToken);
        if (session is null)
        {
            return;
        }

        session.Revoke(_timeProvider.GetUtcNow().UtcDateTime);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
