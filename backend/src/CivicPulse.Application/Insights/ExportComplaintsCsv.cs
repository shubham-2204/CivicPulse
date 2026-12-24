using CivicPulse.Application.Complaints;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Insights;

/// <summary>API-41 role-scoped CSV export (TRD §9.11, §17.1, §17.6).</summary>
public sealed class ExportComplaintsCsv
{
    public const int MaxRows = 1000;

    private readonly IApplicationDbContext _db;
    private readonly IReporterFingerprint _fingerprint;
    private readonly IComplaintTextSearch _textSearch;
    private readonly IGazetteer _gazetteer;
    private readonly TimeProvider _timeProvider;

    public ExportComplaintsCsv(
        IApplicationDbContext db,
        IReporterFingerprint fingerprint,
        IComplaintTextSearch textSearch,
        IGazetteer gazetteer,
        TimeProvider timeProvider)
    {
        _db = db;
        _fingerprint = fingerprint;
        _textSearch = textSearch;
        _gazetteer = gazetteer;
        _timeProvider = timeProvider;
    }

    public async Task<byte[]> ExecuteAsync(
        long userId,
        UserRole role,
        ComplaintFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var applyCategory = role == UserRole.Administrator;
        ListQuery.Validate(filter);
        if (applyCategory && filter.CategoryId is long categoryId)
        {
            var categoryExists = await _db.Categories.AsNoTracking()
                .AnyAsync(c => c.Id == categoryId, cancellationToken);
            if (!categoryExists)
            {
                throw new ValidationException(ErrorCodes.CategoryInvalid);
            }
        }

        var scope = Scope(role, userId);
        var filtered = ListQuery.Apply(scope, filter, _textSearch, applyCategory);
        var rows = await filtered
            .Take(MaxRows)
            .Select(c => new CsvSourceRow(
                c.Reference,
                c.Title,
                c.CategoryId,
                c.DepartmentId,
                c.Status,
                c.ZoneCode,
                c.Address,
                c.Latitude,
                c.Longitude,
                c.CreatedAt,
                c.UpdatedAt,
                c.DueAt,
                c.Anonymous))
            .ToListAsync(cancellationToken);

        var csvRows = await MapAsync(rows, cancellationToken);
        return CsvComplaintExport.Write(csvRows);
    }

    private IQueryable<Complaint> Scope(UserRole role, long userId)
    {
        var complaints = _db.Complaints.AsNoTracking();
        return role switch
        {
            UserRole.Citizen => ComplaintScope.OwnActive(
                complaints, userId, _fingerprint.ForAccount(userId)),
            UserRole.Officer => ComplaintScope.AssignedTo(complaints, userId),
            UserRole.Administrator => ComplaintScope.AllActive(complaints),
            _ => throw new ForbiddenException(ErrorCodes.RoleNotAllowed),
        };
    }

    private async Task<IReadOnlyList<CsvComplaintRow>> MapAsync(
        List<CsvSourceRow> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return Array.Empty<CsvComplaintRow>();
        }

        var categoryIds = rows.Select(r => r.CategoryId).Distinct().ToArray();
        var departmentIds = rows.Select(r => r.DepartmentId).Distinct().ToArray();
        var categories = await _db.Categories.AsNoTracking()
            .Where(c => categoryIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);
        var departments = await _db.Departments.AsNoTracking()
            .Where(d => departmentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        return rows.Select(row => new CsvComplaintRow(
            row.Reference,
            row.Title,
            categories[row.CategoryId].Name,
            departments[row.DepartmentId].Name,
            ComplaintStatusLiteral.ToLiteral(row.Status),
            CsvComplaintExport.ZoneName(_gazetteer, row.ZoneCode),
            row.Address,
            row.Latitude,
            row.Longitude,
            row.CreatedAt,
            row.UpdatedAt,
            row.DueAt,
            SlaCalculator.IsOverdue(row.Status, row.DueAt, now),
            row.Anonymous)).ToArray();
    }

    private sealed record CsvSourceRow(
        string Reference,
        string Title,
        long CategoryId,
        long DepartmentId,
        ComplaintStatus Status,
        string ZoneCode,
        string Address,
        double Latitude,
        double Longitude,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        DateTime DueAt,
        bool Anonymous);
}
