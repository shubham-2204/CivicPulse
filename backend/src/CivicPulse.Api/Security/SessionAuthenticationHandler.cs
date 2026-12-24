using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CivicPulse.Api.Security;

/// <summary>
/// Cookie session authentication (TRD §10.2). Never redirects; failed cookies set SessionRejected.
/// </summary>
public sealed class SessionAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "CivicPulseSession";
    public const string SessionIdClaimType = "sid";

    private readonly ISessionTokenService _tokens;
    private readonly TimeProvider _timeProvider;

    public SessionAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISessionTokenService tokens,
        TimeProvider timeProvider)
        : base(options, logger, encoder)
    {
        _tokens = tokens;
        _timeProvider = timeProvider;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(CookieNames.Session, out var cookie)
            || string.IsNullOrWhiteSpace(cookie))
        {
            return AuthenticateResult.NoResult();
        }

        var token = await _tokens.ValidateAsync(cookie, Context.RequestAborted);
        if (!token.IsValid)
        {
            Context.Items[SessionItems.SessionRejected] = true;
            return AuthenticateResult.NoResult();
        }

        // Resolve only when a cookie is present so anonymous probes (API-01) need no database.
        var db = Context.RequestServices.GetRequiredService<IApplicationDbContext>();

        var sessionId = token.SessionId;
        var row = await (
                from session in db.LoginSessions.AsNoTracking()
                join user in db.Users.AsNoTracking() on session.UserId equals user.Id
                where session.Id == sessionId
                select new SessionAuthRow(
                    session.Id,
                    session.UserId,
                    session.RevokedAt,
                    session.ExpiresAt,
                    user.Id,
                    user.Enabled,
                    user.Role,
                    user.DisplayName,
                    user.Language,
                    user.Theme))
            .SingleOrDefaultAsync(Context.RequestAborted);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (row is null
            || row.SessionUserId != token.UserId
            || row.RevokedAt is not null
            || row.ExpiresAt <= now
            || !row.Enabled)
        {
            Context.Items[SessionItems.SessionRejected] = true;
            return AuthenticateResult.NoResult();
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, row.UserId.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Role, UserRoleLiteral.ToLiteral(row.Role)),
                new Claim(ClaimTypes.Name, row.DisplayName),
                new Claim(SessionIdClaimType, row.SessionId.ToString("D")),
                new Claim("language", LanguageLiteral.ToLiteral(row.Language)),
                new Claim("theme", ThemePreferenceLiteral.ToLiteral(row.Theme)),
            ],
            SchemeName);

        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    private sealed record SessionAuthRow(
        Guid SessionId,
        long SessionUserId,
        DateTime? RevokedAt,
        DateTime ExpiresAt,
        long UserId,
        bool Enabled,
        UserRole Role,
        string DisplayName,
        Language Language,
        ThemePreference Theme);
}
