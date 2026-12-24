namespace CivicPulse.Domain.Entities;

/// <summary>
/// Image bytes held apart from metadata (DATABASE_SCHEMA §8.7, TD-12).
/// Shared primary key with <see cref="ComplaintEvidence"/>.
/// </summary>
public sealed class EvidenceContent
{
    private EvidenceContent()
    {
    }

    public long EvidenceId { get; private set; }

    public ComplaintEvidence Evidence { get; private set; } = null!;

    public byte[] Content { get; private set; } = null!;

    public static EvidenceContent Create(long evidenceId, byte[] content)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(evidenceId);
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0)
        {
            throw new ArgumentException("Evidence content must not be empty.", nameof(content));
        }

        return new EvidenceContent
        {
            EvidenceId = evidenceId,
            Content = content,
        };
    }

    public static EvidenceContent CreateFor(ComplaintEvidence evidence, byte[] content)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0)
        {
            throw new ArgumentException("Evidence content must not be empty.", nameof(content));
        }

        return new EvidenceContent
        {
            Evidence = evidence,
            Content = content,
        };
    }
}
