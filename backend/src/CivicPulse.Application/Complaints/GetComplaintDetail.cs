using CivicPulse.Application.Access;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-23 complaint detail with private timeline (TRD §9.8).</summary>
public sealed class GetComplaintDetail
{
    private readonly IApplicationDbContext _db;
    private readonly ComplaintAccessPolicy _access;
    private readonly TimeProvider _timeProvider;

    public GetComplaintDetail(
        IApplicationDbContext db,
        ComplaintAccessPolicy access,
        TimeProvider timeProvider)
    {
        _db = db;
        _access = access;
        _timeProvider = timeProvider;
    }

    public async Task<ComplaintDetailResult> ExecuteAsync(
        long complaintId,
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == complaintId, cancellationToken);
        _access.EnsureCanRead(userId, role, complaint);
        ArgumentNullException.ThrowIfNull(complaint);

        var category = await _db.Categories.AsNoTracking()
            .SingleAsync(c => c.Id == complaint.CategoryId, cancellationToken);
        var department = await _db.Departments.AsNoTracking()
            .SingleAsync(d => d.Id == complaint.DepartmentId, cancellationToken);

        string? officerName = null;
        if (complaint.AssignedOfficerId is long officerId)
        {
            officerName = await _db.Users.AsNoTracking()
                .Where(u => u.Id == officerId)
                .Select(u => u.DisplayName)
                .SingleOrDefaultAsync(cancellationToken);
        }

        var evidenceRows = await _db.ComplaintEvidence.AsNoTracking()
            .Where(e => e.ComplaintId == complaint.Id)
            .OrderBy(e => e.Id)
            .Select(e => new EvidenceSourceRow(
                e.Id,
                e.Purpose,
                e.ContentType,
                e.Width,
                e.Height,
                e.CreatedAt))
            .ToListAsync(cancellationToken);

        var evidence = evidenceRows.Select(e => new EvidenceItem(
            e.Id,
            EvidencePurposeLiteral.ToLiteral(e.Purpose),
            ImageContentTypeLiteral.ToLiteral(e.ContentType),
            e.Width,
            e.Height,
            e.CreatedAt)).ToArray();

        var events = await _db.ComplaintEvents.AsNoTracking()
            .Where(e => e.ComplaintId == complaint.Id)
            .OrderBy(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .Select(e => new TimelineSourceRow(
                e.Id,
                e.EventCode,
                e.ToStatus,
                e.Note,
                e.NoteKind,
                e.SubjectName,
                e.ActorUserId,
                e.CreatedAt))
            .ToListAsync(cancellationToken);

        var actorIds = events.Select(e => e.ActorUserId).Distinct().ToArray();
        var actors = await _db.Users.AsNoTracking()
            .Where(u => actorIds.Contains(u.Id))
            .Select(u => new ActorRow(u.Id, u.Email, u.DisplayName))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var timeline = events.Select(e =>
        {
            actors.TryGetValue(e.ActorUserId, out var actor);
            var isAnonymousActor = actor is not null
                && string.Equals(actor.Email, AnonymousAccount.Email, StringComparison.Ordinal);
            return new TimelineEventItem(
                e.Id,
                ComplaintEventCodeLiteral.ToLiteral(e.EventCode),
                ComplaintStatusLiteral.ToLiteral(e.ToStatus),
                e.Note,
                NoteKindLiteral.ToLiteral(e.NoteKind),
                e.SubjectName,
                isAnonymousActor ? AnonymousAccount.DisplayName : (actor?.DisplayName ?? AnonymousAccount.DisplayName),
                isAnonymousActor,
                e.CreatedAt);
        }).ToArray();

        var isOwner = _access.IsOwner(userId, role, complaint);
        var isAssigned = ComplaintAccessPolicy.IsAssignedOfficer(userId, role, complaint);
        var actorKind = ComplaintListMapper.ResolveActorKind(role, isOwner, isAssigned);
        var actions = ComplaintListMapper.ActionsFor(
            actorKind,
            complaint.Status,
            isDeleted: false,
            includeRestore: false);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var list = ComplaintListMapper.ToListItem(complaint, category, department, officerName, now);

        return new ComplaintDetailResult(
            list.Id,
            list.Reference,
            list.Title,
            list.Address,
            list.Status,
            list.Overdue,
            list.DueAt,
            list.CreatedAt,
            list.UpdatedAt,
            list.Category,
            list.Department,
            list.ZoneCode,
            list.Anonymous,
            list.AssignedOfficerName,
            complaint.Description,
            complaint.Latitude,
            complaint.Longitude,
            ComplaintListMapper.ReportedBy(complaint, isOwner),
            complaint.ResolvedAt,
            complaint.ClosedAt,
            evidence,
            timeline,
            actions);
    }

    private sealed record EvidenceSourceRow(
        long Id,
        EvidencePurpose Purpose,
        ImageContentType ContentType,
        int Width,
        int Height,
        DateTime CreatedAt);

    private sealed record TimelineSourceRow(
        long Id,
        ComplaintEventCode EventCode,
        ComplaintStatus ToStatus,
        string? Note,
        NoteKind NoteKind,
        string? SubjectName,
        long ActorUserId,
        DateTime CreatedAt);

    private sealed record ActorRow(long Id, string Email, string DisplayName);
}
