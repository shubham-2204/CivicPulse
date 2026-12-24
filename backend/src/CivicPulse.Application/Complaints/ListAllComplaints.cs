using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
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
            .Skip(filter.Page * ListQuery.PageSize)
            .Take(ListQuery.PageSize)
            .Rows()
            .ToListAsync(cancellationToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var items = await ComplaintListHydrator.MapAsync(_db, rows, now, cancellationToken);
        return ListQuery.ToPage(items, filter.Page, totalItems);
    }
}
