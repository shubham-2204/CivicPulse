namespace CivicPulse.Domain.Entities;

/// <summary>Server-side session row (DATABASE_SCHEMA §8.4). Id is the token jti.</summary>
public sealed class LoginSession
{
    private LoginSession()
    {
    }

    public Guid Id { get; private set; }

    public long UserId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public static LoginSession Open(
        Guid id,
        long userId,
        DateTime createdAtUtc,
        DateTime expiresAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Session id is required.", nameof(id));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userId);

        if (expiresAtUtc <= createdAtUtc)
        {
            throw new ArgumentException("expires_at must be after created_at.", nameof(expiresAtUtc));
        }

        return new LoginSession
        {
            Id = id,
            UserId = userId,
            CreatedAt = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc),
            ExpiresAt = DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc),
        };
    }

    public void Revoke(DateTime revokedAtUtc)
    {
        RevokedAt ??= DateTime.SpecifyKind(revokedAtUtc, DateTimeKind.Utc);
    }
}
