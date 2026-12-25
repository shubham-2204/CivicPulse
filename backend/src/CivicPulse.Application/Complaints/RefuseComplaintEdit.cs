using CivicPulse.Application.Access;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>Refuse complaint edits; reports are not editable after submit.</summary>
public sealed class RefuseComplaintEdit
{
    private readonly IApplicationDbContext _db;
    private readonly ComplaintAccessPolicy _access;

    public RefuseComplaintEdit(IApplicationDbContext db, ComplaintAccessPolicy access)
    {
        _db = db;
        _access = access;
    }

    public async Task ExecuteAsync(
        long complaintId,
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        var complaint = await _db.Complaints.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == complaintId, cancellationToken);

        if (!ComplaintAccessPolicy.Exists(complaint))
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        if (!_access.IsOwner(userId, role, complaint!))
        {
            throw new ForbiddenException(ErrorCodes.ReportNotAvailable);
        }

        throw new MethodNotAllowedException(ErrorCodes.EditNotAllowed);
    }
}
