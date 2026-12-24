using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Accounts;

public sealed class SignIn
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ISessionTokenService _tokens;
    private readonly TimeProvider _timeProvider;

    public SignIn(
        IApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ISessionTokenService tokens,
        TimeProvider timeProvider)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokens = tokens;
        _timeProvider = timeProvider;
    }

    public async Task<SignInResult> ExecuteAsync(
        string? email,
        string? password,
        bool callerIsAuthenticated,
        int sessionMinutes,
        CancellationToken cancellationToken = default)
    {
        if (callerIsAuthenticated)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            throw new UnauthenticatedException(ErrorCodes.InvalidCredentials);
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .SingleOrDefaultAsync(row => row.Email == normalizedEmail, cancellationToken);

        if (user is null
            || !user.Enabled
            || string.Equals(user.Email, AnonymousAccount.Email, StringComparison.Ordinal))
        {
            throw new UnauthenticatedException(ErrorCodes.InvalidCredentials);
        }

        if (!_passwordHasher.Verify(password, user.PasswordHash))
        {
            throw new UnauthenticatedException(ErrorCodes.InvalidCredentials);
        }

        var now = _timeProvider.GetUtcNow();
        var expires = now.AddMinutes(sessionMinutes);
        var sessionId = Guid.NewGuid();
        var session = LoginSession.Open(sessionId, user.Id, now.UtcDateTime, expires.UtcDateTime);
        _db.LoginSessions.Add(session);
        await _db.SaveChangesAsync(cancellationToken);

        var token = _tokens.Issue(user.Id, sessionId, expires);
        return new SignInResult(
            UserId: user.Id,
            SessionId: sessionId,
            Token: token,
            ExpiresAt: expires,
            DisplayName: user.DisplayName,
            Role: UserRoleLiteral.ToLiteral(user.Role),
            LandingPath: LandingPaths.For(user.Role),
            Language: LanguageLiteral.ToLiteral(user.Language),
            Theme: ThemePreferenceLiteral.ToLiteral(user.Theme));
    }
}

public sealed record SignInResult(
    long UserId,
    Guid SessionId,
    string Token,
    DateTimeOffset ExpiresAt,
    string DisplayName,
    string Role,
    string LandingPath,
    string Language,
    string Theme);
