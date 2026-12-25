using CivicPulse.Application.Access;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Complaints;

/// <summary>Citizen soft delete of a complaint.</summary>
public sealed class SoftDeleteComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly ComplaintAccessPolicy _access;
    private readonly IApplicationDbContext _db;
    private readonly EnsureAnonymousAccount _anonymous;
    private readonly TimeProvider _timeProvider;

    public SoftDeleteComplaint(
        ComplaintLockService locks,
        ComplaintAccessPolicy access,
        IApplicationDbContext db,
        EnsureAnonymousAccount anonymous,
        TimeProvider timeProvider)
    {
        _locks = locks;
        _access = access;
        _db = db;
        _anonymous = anonymous;
        _timeProvider = timeProvider;
    }

    public Task<ComplaintActionResult> ExecuteAsync(
        long complaintId,
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        return CitizenComplaintTransition.ExecuteAsync(
            _locks,
            _access,
            _db,
            _anonymous,
            _timeProvider,
            complaintId,
            userId,
            role,
            (_, _) => Task.CompletedTask,
            (complaint, now) => (complaint.SoftDelete(now), null),
            deleted: true,
            cancellationToken: cancellationToken);
    }
}
