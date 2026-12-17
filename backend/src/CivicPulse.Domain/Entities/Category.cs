namespace CivicPulse.Domain.Entities;

/// <summary>Complaint category (DATABASE_SCHEMA §8.2). Seed-only; private setters.</summary>
public sealed class Category
{
    private Category()
    {
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public long DepartmentId { get; private set; }

    public string IconCode { get; private set; } = null!;

    public int TargetHours { get; private set; }
}
