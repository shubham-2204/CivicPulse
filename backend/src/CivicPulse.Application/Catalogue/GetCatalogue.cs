using CivicPulse.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Catalogue;

/// <summary>API-07 — departments and categories with target hours (TRD §9.4).</summary>
public sealed class GetCatalogue
{
    private readonly IApplicationDbContext _db;

    public GetCatalogue(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CatalogueResult> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var departments = await _db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .Select(d => new CatalogueDepartment(d.Id, d.Code, d.Name, d.Enabled))
            .ToListAsync(cancellationToken);

        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CatalogueCategory(
                c.Id,
                c.Code,
                c.Name,
                c.DepartmentId,
                c.TargetHours,
                c.IconCode))
            .ToListAsync(cancellationToken);

        return new CatalogueResult(departments, categories);
    }
}

public sealed record CatalogueResult(
    IReadOnlyList<CatalogueDepartment> Departments,
    IReadOnlyList<CatalogueCategory> Categories);

public sealed record CatalogueDepartment(long Id, string Code, string Name, bool Enabled);

public sealed record CatalogueCategory(
    long Id,
    string Code,
    string Name,
    long DepartmentId,
    int TargetHours,
    string IconCode);
