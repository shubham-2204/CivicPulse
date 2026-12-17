namespace CivicPulse.Domain.Entities;

/// <summary>Citizen support association (DATABASE_SCHEMA §8.10). Fluent config is IMP-057.</summary>
public sealed class ComplaintSupport
{
    private ComplaintSupport()
    {
    }

    public long ComplaintId { get; private set; }

    public long CitizenId { get; private set; }

    public DateTime CreatedAt { get; private set; }
}
