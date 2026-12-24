namespace CivicPulse.Application.Security;

/// <summary>Issue and validate the signed session JWT (TRD §10.2, TD-07).</summary>
public interface ISessionTokenService
{
    string Issue(long userId, Guid sessionId, DateTimeOffset expiresAt);

    Task<SessionTokenValidationResult> ValidateAsync(
        string token,
        CancellationToken cancellationToken = default);
}

public sealed record SessionTokenValidationResult(
    bool IsValid,
    long UserId,
    Guid SessionId,
    DateTimeOffset ExpiresAt);
