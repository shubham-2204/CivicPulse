using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain;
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
            .Skip(filter.Page * Limits.PageSize)
            .Take(Limits.PageSize)
            .ToListAsync(cancellationToken);

        var items = await MapListAsync(rows, cancellationToken);
        return new MyComplaintsResult(ListQuery.ToPage(items, filter.Page, totalItems), counts);
    }

    private async Task<IReadOnlyList<ComplaintListItem>> MapListAsync(
        List<Domain.Entities.Complaint> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return Array.Empty<ComplaintListItem>();
        }

        var categoryIds = rows.Select(r => r.CategoryId).Distinct().ToArray();
        var departmentIds = rows.Select(r => r.DepartmentId).Distinct().ToArray();
        var officerIds = rows
            .Where(r => r.AssignedOfficerId is not null)
            .Select(r => r.AssignedOfficerId!.Value)
            .Distinct()
            .ToArray();

        var categories = await _db.Categories.AsNoTracking()
            .Where(c => categoryIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);
        var departments = await _db.Departments.AsNoTracking()
            .Where(d => departmentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, cancellationToken);
        var officers = officerIds.Length == 0
            ? new Dictionary<long, string>()
            : await _db.Users.AsNoTracking()
                .Where(u => officerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.DisplayName, cancellationToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        return rows.Select(row =>
        {
            var category = categories[row.CategoryId];
            var department = departments[row.DepartmentId];
            string? officerName = null;
            if (row.AssignedOfficerId is long oid)
            {
                officers.TryGetValue(oid, out officerName);
            }

            return ComplaintListMapper.ToListItem(row, category, department, officerName, now);
        }).ToArray();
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
