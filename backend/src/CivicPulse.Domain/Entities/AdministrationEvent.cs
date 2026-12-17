namespace CivicPulse.Domain.Entities;

/// <summary>Officer admin audit row (DATABASE_SCHEMA §8.9). Fluent config is IMP-057.</summary>
public sealed class AdministrationEvent
{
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
    /// Writes create/enable/disable audit (KL-12). Note stays null until DBO-02 is decided.
    /// </summary>
    public static AdministrationEvent Create(
        AdministrationEventCode eventCode,
        long actorUserId,
        long targetUserId,
        DateTime createdAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actorUserId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetUserId);

        return new AdministrationEvent
        {
            EventCode = eventCode,
            ActorUserId = actorUserId,
            TargetUserId = targetUserId,
            Note = null,
            CreatedAt = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc),
        };
    }
}
