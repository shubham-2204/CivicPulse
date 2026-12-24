using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-19 own active complaints with status counts (TRD §9.7, §17.1).</summary>
public sealed class ListMyComplaints
{
    private readonly IApplicationDbContext _db;
    private readonly IReporterFingerprint _fingerprint;
    private readonly IComplaintTextSearch _textSearch;
    private readonly TimeProvider _timeProvider;

    public ListMyComplaints(
        IApplicationDbContext db,
        IReporterFingerprint fingerprint,
        IComplaintTextSearch textSearch,
        TimeProvider timeProvider)
    {
        _db = db;
        _fingerprint = fingerprint;
        _textSearch = textSearch;
        _timeProvider = timeProvider;
    }

    public async Task<MyComplaintsResult> ExecuteAsync(
        long userId,
        UserRole role,
        ComplaintFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        ListQuery.Validate(filter);
        var fingerprint = _fingerprint.ForAccount(userId);
        var scope = ComplaintScope.OwnActive(_db.Complaints.AsNoTracking(), userId, fingerprint);

        var countRows = await scope
            .GroupBy(c => c.Status)
            .Select(g => new StatusCountRow(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        var counts = new StatusCounts(
            CountOf(countRows, ComplaintStatus.Reported),
            CountOf(countRows, ComplaintStatus.Assigned),
            CountOf(countRows, ComplaintStatus.InProgress),
            CountOf(countRows, ComplaintStatus.Resolved),
            CountOf(countRows, ComplaintStatus.Closed),
            CountOf(countRows, ComplaintStatus.Rejected));

        var filtered = ListQuery.Apply(scope, filter, _textSearch);
        var totalItems = await filtered.CountAsync(cancellationToken);
        var rows = await filtered
            .Skip(filter.Page * ListQuery.PageSize)
            .Take(ListQuery.PageSize)
            .ToListAsync(cancellationToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var items = await ComplaintListHydrator.MapAsync(_db, rows, now, cancellationToken);
        return new MyComplaintsResult(ListQuery.ToPage(items, filter.Page, totalItems), counts);
    }

    private static int CountOf(IReadOnlyList<StatusCountRow> rows, ComplaintStatus status)
    {
        foreach (var row in rows)
        {
            if (row.Status == status)
            {
                return row.Count;
            }
        }

        return 0;
    }

    private sealed record StatusCountRow(ComplaintStatus Status, int Count);
}
