using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Administration;

/// <summary>API-42 list officers including disabled (TRD §9.12).</summary>
public sealed class ListOfficers
{
    private readonly IApplicationDbContext _db;

    public ListOfficers(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<OfficerListResult> ExecuteAsync(
        UserRole role,
        long? departmentId,
        bool? enabled,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Administrator)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        var query = _db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Officer);

        if (departmentId is long deptId)
        {
            query = query.Where(u => u.DepartmentId == deptId);
        }

        if (enabled is bool enabledFilter)
        {
            query = query.Where(u => u.Enabled == enabledFilter);
        }

        var officers = await query
            .OrderBy(u => u.DisplayName)
            .ThenBy(u => u.Id)
            .ToListAsync(cancellationToken);

        var departmentIds = officers
            .Where(o => o.DepartmentId is not null)
            .Select(o => o.DepartmentId!.Value)
            .Distinct()
            .ToArray();

        var departments = await _db.Departments.AsNoTracking()
            .Where(d => departmentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, cancellationToken);

        var items = officers.Select(o => ToItem(o, departments)).ToArray();
        return new OfficerListResult(items);
    }

    internal static OfficerListItem ToItem(
        User officer,
        IReadOnlyDictionary<long, Department> departments)
    {
        var departmentId = officer.DepartmentId
            ?? throw new InvalidOperationException("Officer row missing department_id.");
        var department = departments[departmentId];
        return new OfficerListItem(
            officer.Id,
            officer.DisplayName,
            officer.Email,
            new OfficerDepartmentRef(department.Id, department.Name),
            officer.Enabled,
            officer.CreatedAt);
    }
}
