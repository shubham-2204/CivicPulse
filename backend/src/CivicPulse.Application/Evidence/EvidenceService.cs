using CivicPulse.Application.Imaging;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using CivicPulse.Domain.Entities;

namespace CivicPulse.Application.Evidence;

/// <summary>
/// Validates purpose rules and stores sanitised evidence metadata + bytes (TRD §15.5).
/// </summary>
public sealed class EvidenceService
{
    private readonly IApplicationDbContext _db;
    private readonly IImageSanitizer _sanitizer;
    private readonly TimeProvider _timeProvider;

    public EvidenceService(
        IApplicationDbContext db,
        IImageSanitizer sanitizer,
        TimeProvider timeProvider)
    {
        _db = db;
        _sanitizer = sanitizer;
        _timeProvider = timeProvider;
    }

    public async Task<ComplaintEvidence> AddAsync(
        long complaintId,
        EvidencePurpose purpose,
        ReadOnlyMemory<byte> bytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(complaintId);
        if (purpose is not (EvidencePurpose.Original or EvidencePurpose.Repair))
        {
            throw new ValidationException(ErrorCodes.ValidationFailed);
        }

        var sanitized = _sanitizer.Sanitize(bytes.Span, cancellationToken);
        var meta = ComplaintEvidence.Create(
            complaintId,
            purpose,
            sanitized.ContentType,
            sanitized.Width,
            sanitized.Height,
            sanitized.Bytes.Length,
            _timeProvider.GetUtcNow().UtcDateTime);

        _db.ComplaintEvidence.Add(meta);
        await _db.SaveChangesAsync(cancellationToken);

        _db.EvidenceContents.Add(EvidenceContent.Create(meta.Id, sanitized.Bytes));
        await _db.SaveChangesAsync(cancellationToken);
        return meta;
    }
}
