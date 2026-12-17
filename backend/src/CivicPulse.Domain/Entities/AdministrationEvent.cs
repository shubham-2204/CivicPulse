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
}
