using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-20 own deleted complaints (TRD §9.7, TA-14).</summary>
public sealed class ListMyDeletedComplaints
{
    private readonly IApplicationDbContext _db;
    private readonly IReporterFingerprint _fingerprint;

    public ListMyDeletedComplaints(IApplicationDbContext db, IReporterFingerprint fingerprint)
    {
        _db = db;
        _fingerprint = fingerprint;
    }

    public async Task<PageResult<DeletedComplaintListItem>> ExecuteAsync(
        long userId,
        UserRole role,
        int page,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        var filter = new ComplaintFilter { Page = page };
        ListQuery.Validate(filter);

        var fingerprint = _fingerprint.ForAccount(userId);
        var scope = ComplaintScope.OwnDeleted(_db.Complaints.AsNoTracking(), userId, fingerprint);
        var ordered = scope
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id);

        var totalItems = await ordered.CountAsync(cancellationToken);
        var rows = await ordered
            .Skip(page * ListQuery.PageSize)
            .Take(ListQuery.PageSize)
            .Select(c => new DeletedComplaintListItem(
                c.Id,
                c.Reference,
                c.Title,
                c.Address,
                c.DeletedAt!.Value))
            .ToListAsync(cancellationToken);

        var items = rows;

        return ListQuery.ToPage(items, page, totalItems);
    }
}
