using CivicPulse.Application.Imaging;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.Application.Evidence;

/// <summary>
/// Validates purpose rules and stores sanitised evidence metadata + bytes (TRD §15.5).
/// </summary>
public class EvidenceService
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
        var sanitized = await _sanitizer.SanitizeAsync(bytes, cancellationToken);
        return await AddSanitizedAsync(complaintId, purpose, sanitized, cancellationToken);
    }

    /// <summary>Stores already-sanitised bytes (photo work done before the DB transaction opens).</summary>
    public virtual async Task<ComplaintEvidence> AddSanitizedAsync(
        long complaintId,
        EvidencePurpose purpose,
        SanitizedImage sanitized,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sanitized);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(complaintId);
        if (purpose is not (EvidencePurpose.Original or EvidencePurpose.Repair))
        {
            throw new ValidationException(ErrorCodes.ValidationFailed);
        }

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
