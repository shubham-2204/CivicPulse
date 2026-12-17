namespace CivicPulse.Domain.Entities;

/// <summary>Citizen support association (DATABASE_SCHEMA §8.10).</summary>
public sealed class ComplaintSupport
{
    private ComplaintSupport()
    {
    }

    public long ComplaintId { get; private set; }

    public long CitizenId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static ComplaintSupport Create(long complaintId, long citizenId, DateTime createdAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(complaintId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(citizenId);

        return new ComplaintSupport
        {
            ComplaintId = complaintId,
            CitizenId = citizenId,
            CreatedAt = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc),
        };
    }
}
