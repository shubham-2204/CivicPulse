using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Application.Complaints;

/// <summary>Officer start work on an assigned complaint.</summary>
public sealed class StartWorkComplaint
{
    private readonly ComplaintLockService _locks;
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public StartWorkComplaint(
        ComplaintLockService locks,
        IApplicationDbContext db,
        TimeProvider timeProvider)
    {
        _locks = locks;
        _db = db;
        _timeProvider = timeProvider;
    }

    public Task<ComplaintActionResult> ExecuteAsync(
        long complaintId,
        long actorUserId,
        UserRole role,
        string? note,
        CancellationToken cancellationToken = default)
    {
        return OfficerNoteTransition.ExecuteAsync(
            _locks,
            _db,
            _timeProvider,
            complaintId,
            actorUserId,
            role,
            note,
            ComplaintAction.StartWork,
            (complaint, now) => complaint.StartWork(now),
            cancellationToken);
    }
}
