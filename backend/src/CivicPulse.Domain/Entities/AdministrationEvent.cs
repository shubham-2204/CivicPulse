using CivicPulse.Domain.Enums;

namespace CivicPulse.Domain.Entities;

/// <summary>Officer admin audit row (DATABASE_SCHEMA §8.9, §18.2.1 DBO-02).</summary>
public sealed class AdministrationEvent
{
    public const int NoteMaxLength = 400;

    private AdministrationEvent()
    {
    }

    public long Id { get; private set; }

    public AdministrationEventCode EventCode { get; private set; }

    public long ActorUserId { get; private set; }

    public long TargetUserId { get; private set; }

    public string? Note { get; private set; }

    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Writes create/enable/disable audit (KL-12; DBO-02 / OD-8: null, empty and whitespace-only
    /// notes normalize to <see langword="null"/>; non-empty notes are trimmed).
    /// </summary>
    public static AdministrationEvent Create(
        AdministrationEventCode eventCode,
        long actorUserId,
        long targetUserId,
        DateTime createdAtUtc,
        string? note = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actorUserId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetUserId);

        return new AdministrationEvent
        {
            EventCode = eventCode,
            ActorUserId = actorUserId,
            TargetUserId = targetUserId,
            Note = NormalizeNote(note),
            CreatedAt = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc),
        };
    }

    public static string? NormalizeNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var trimmed = note.Trim();
        if (trimmed.Length > NoteMaxLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(note),
                trimmed.Length,
                $"Administration event note cannot exceed {NoteMaxLength} characters.");
        }

        return trimmed;
    }
}
