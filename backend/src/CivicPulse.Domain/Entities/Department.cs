namespace CivicPulse.Domain.Entities;

/// <summary>Municipal department. Seed-only; private setters.</summary>
public sealed class Department
{
    private Department()
    {
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public bool Enabled { get; private set; }
}
