using System.Globalization;
using CivicPulse.Application.Security;
using CivicPulse.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CivicPulse.Infrastructure.Security;

/// <summary>HS256 session JWT: sub, jti, iat, exp only (TRD §10.2).</summary>
public sealed class JwtSessionTokenService : ISessionTokenService
{
    private const string SubClaim = "sub";
    private const string JtiClaim = "jti";

    private static readonly JsonWebTokenHandler _handler = new() { MapInboundClaims = false };

    private readonly SymmetricSecurityKey _signingKey;
    private readonly TimeProvider _timeProvider;
    private readonly TokenValidationParameters _validationParameters;

    public JwtSessionTokenService(IOptions<SecurityOptions> security, TimeProvider timeProvider)
        : this(DecodeSigningKey(security), timeProvider)
    {
    }

    public JwtSessionTokenService(byte[] signingKey, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(signingKey);
        ArgumentNullException.ThrowIfNull(timeProvider);
        if (signingKey.Length < 32)
        {
            throw new ArgumentException("Session signing key must be at least 32 bytes.", nameof(signingKey));
        }

        _signingKey = new SymmetricSecurityKey(signingKey);
        _timeProvider = timeProvider;
        _validationParameters = CreateValidationParameters(_signingKey, timeProvider);
    }

    public string Issue(long userId, Guid sessionId, DateTimeOffset expiresAt)
    {
        var now = _timeProvider.GetUtcNow();
        if (expiresAt <= now)
        {
            throw new ArgumentOutOfRangeException(nameof(expiresAt), expiresAt, "Expiry must be in the future.");
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Claims = new Dictionary<string, object>
            {
                [SubClaim] = userId.ToString(CultureInfo.InvariantCulture),
                [JtiClaim] = sessionId.ToString("D"),
            },
            IssuedAt = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256),
        };

        return _handler.CreateToken(descriptor);
    }

    public async Task<SessionTokenValidationResult> ValidateAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Invalid();
        }

        cancellationToken.ThrowIfCancellationRequested();
        var result = await _handler.ValidateTokenAsync(token, _validationParameters);
        if (!result.IsValid || result.SecurityToken is not JsonWebToken jwt)
        {
            return Invalid();
        }

        return TryReadClaims(jwt, out var parsed) ? parsed : Invalid();
    }

    private static bool TryReadClaims(JsonWebToken jwt, out SessionTokenValidationResult parsed)
    {
        parsed = Invalid();
        if (!string.Equals(jwt.Alg, SecurityAlgorithms.HmacSha256, StringComparison.Ordinal))
        {
            return false;
        }

        var subject = jwt.Subject ?? jwt.GetClaim(SubClaim)?.Value;
        if (!long.TryParse(subject, NumberStyles.Integer, CultureInfo.InvariantCulture, out var userId)
            || userId <= 0)
        {
            return false;
        }

        var jti = jwt.GetClaim(JtiClaim)?.Value ?? jwt.Id;
        if (!Guid.TryParse(jti, out var sessionId) || sessionId == Guid.Empty)
        {
            return false;
        }

        parsed = new SessionTokenValidationResult(
            IsValid: true,
            UserId: userId,
            SessionId: sessionId,
            ExpiresAt: new DateTimeOffset(DateTime.SpecifyKind(jwt.ValidTo, DateTimeKind.Utc)));
        return true;
    }

    private static SessionTokenValidationResult Invalid() =>
        new(IsValid: false, UserId: 0, SessionId: Guid.Empty, ExpiresAt: DateTimeOffset.MinValue);

    private static byte[] DecodeSigningKey(IOptions<SecurityOptions> security)
    {
        ArgumentNullException.ThrowIfNull(security);
        var encoded = security.Value.SessionSigningKey;
        if (string.IsNullOrWhiteSpace(encoded))
        {
            throw new InvalidOperationException(
                "Configuration setting 'Security:SessionSigningKey' is missing or too weak. See README section \"Secrets\".");
        }

        try
        {
            var keyBytes = Convert.FromBase64String(encoded);
            if (keyBytes.Length < 32)
            {
                throw new InvalidOperationException(
                    "Configuration setting 'Security:SessionSigningKey' is missing or too weak. See README section \"Secrets\".");
            }

            return keyBytes;
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "Configuration setting 'Security:SessionSigningKey' is missing or too weak. See README section \"Secrets\".",
                exception);
        }
    }

    private static TokenValidationParameters CreateValidationParameters(
        SymmetricSecurityKey signingKey,
        TimeProvider timeProvider) =>
        new()
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.Zero,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            LifetimeValidator = (_, expires, _, _) =>
            {
                var now = timeProvider.GetUtcNow().UtcDateTime;
                return expires is not null && now < expires.Value;
            },
        };
}
