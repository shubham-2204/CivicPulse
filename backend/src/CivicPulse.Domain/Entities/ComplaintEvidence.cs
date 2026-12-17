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
}
