using CivicPulse.Application.Access;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-24 evidence image bytes (TRD §9.8, §15.5).</summary>
public sealed class GetEvidenceContent
{
    private readonly IApplicationDbContext _db;
    private readonly ComplaintAccessPolicy _access;

    public GetEvidenceContent(IApplicationDbContext db, ComplaintAccessPolicy access)
    {
        _db = db;
        _access = access;
    }

    public async Task<EvidenceContentResult> ExecuteAsync(
        long complaintId,
        long evidenceId,
        long userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _db.Complaints.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == complaintId, cancellationToken);
        _access.EnsureCanRead(userId, role, complaint);

        var meta = await _db.ComplaintEvidence.AsNoTracking()
            .SingleOrDefaultAsync(
                e => e.Id == evidenceId && e.ComplaintId == complaintId,
                cancellationToken);
        if (meta is null)
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        var content = await _db.EvidenceContents.AsNoTracking()
            .SingleOrDefaultAsync(e => e.EvidenceId == evidenceId, cancellationToken);
        if (content is null)
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        return new EvidenceContentResult(
            content.Content,
            ImageContentTypeLiteral.ToLiteral(meta.ContentType));
    }
}

public sealed record EvidenceContentResult(byte[] Bytes, string ContentType);
