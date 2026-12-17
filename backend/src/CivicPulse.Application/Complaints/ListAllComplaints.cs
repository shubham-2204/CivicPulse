using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-22 administrator all-complaints queue (TRD §9.7, §17.1).</summary>
public sealed class ListAllComplaints
{
    private readonly IApplicationDbContext _db;
    private readonly IComplaintTextSearch _textSearch;
    private readonly TimeProvider _timeProvider;

    public ListAllComplaints(
        IApplicationDbContext db,
        IComplaintTextSearch textSearch,
        TimeProvider timeProvider)
    {
        _db = db;
        _textSearch = textSearch;
        _timeProvider = timeProvider;
    }

    public async Task<PageResult<ComplaintListItem>> ExecuteAsync(
        UserRole role,
        ComplaintFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (role != UserRole.Administrator)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        ListQuery.Validate(filter);

        if (filter.CategoryId is long categoryId)
        {
            var categoryExists = await _db.Categories.AsNoTracking()
                .AnyAsync(c => c.Id == categoryId, cancellationToken);
            if (!categoryExists)
            {
                throw new ValidationException(ErrorCodes.CategoryInvalid);
            }
        }

        var scope = ComplaintScope.AllActive(_db.Complaints.AsNoTracking());
        var filtered = ListQuery.Apply(scope, filter, _textSearch, applyCategory: true);
        var totalItems = await filtered.CountAsync(cancellationToken);
        var rows = await filtered
            .Skip(filter.Page * Limits.PageSize)
            .Take(Limits.PageSize)
            .ToListAsync(cancellationToken);

        var items = await MapListAsync(rows, cancellationToken);
        return ListQuery.ToPage(items, filter.Page, totalItems);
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
}
