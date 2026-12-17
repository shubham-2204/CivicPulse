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
}
