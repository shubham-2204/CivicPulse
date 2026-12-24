using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-21 officer assigned-work list (TRD §9.7, §17.1).</summary>
public sealed class ListAssignedComplaints
{
    private readonly IApplicationDbContext _db;
    private readonly IComplaintTextSearch _textSearch;
    private readonly TimeProvider _timeProvider;

    public ListAssignedComplaints(
        IApplicationDbContext db,
        IComplaintTextSearch textSearch,
        TimeProvider timeProvider)
    {
        _db = db;
        _textSearch = textSearch;
        _timeProvider = timeProvider;
    }

    public async Task<PageResult<ComplaintListItem>> ExecuteAsync(
        long officerId,
        UserRole role,
        ComplaintFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (role != UserRole.Officer)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        ListQuery.Validate(filter);

        var scope = ComplaintScope.AssignedTo(_db.Complaints.AsNoTracking(), officerId);
        var filtered = ListQuery.Apply(scope, filter, _textSearch);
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
