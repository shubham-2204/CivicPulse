using CivicPulse.Domain.Enums;

namespace CivicPulse.Domain.Entities;

/// <summary>Photograph metadata (DATABASE_SCHEMA §8.6). Append-only.</summary>
public sealed class ComplaintEvidence
{
    private ComplaintEvidence()
    {
    }

    public long Id { get; private set; }

    public long ComplaintId { get; private set; }

    public EvidencePurpose Purpose { get; private set; }

    public ImageContentType ContentType { get; private set; }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public int ByteSize { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static ComplaintEvidence Create(
        long complaintId,
        EvidencePurpose purpose,
        ImageContentType contentType,
        int width,
        int height,
        int byteSize,
        DateTime createdAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(complaintId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(byteSize);

        return new ComplaintEvidence
        {
            ComplaintId = complaintId,
            Purpose = purpose,
            ContentType = contentType,
            Width = width,
            Height = height,
            ByteSize = byteSize,
            CreatedAt = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc),
        };
    }
}
