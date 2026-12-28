using CivicPulse.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace CivicPulse.Api.Security;

/// <summary>
/// Writes the five CivicPulse cookies with the attributes the SPA and session layer expect.
/// </summary>
public sealed class CookieWriter
{
    public const int PreferenceMaxAgeSeconds = 31_536_000;

    private readonly IOptions<SecurityOptions> _security;

    public CookieWriter(IOptions<SecurityOptions> security)
    {
        _security = security;
    }

    public bool Secure => _security.Value.CookieSecure;

    public CookieOptions SessionOptions(DateTimeOffset expiresAt) =>
        new()
        {
            HttpOnly = true,
            Secure = Secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = expiresAt.UtcDateTime,
            IsEssential = true,
        };

    public CookieOptions AntiforgeryCookieOptions() =>
        new()
        {
            HttpOnly = true,
            Secure = Secure,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true,
        };

    public CookieOptions XsrfTokenOptions() =>
        new()
        {
            HttpOnly = false,
            Secure = Secure,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true,
        };

    public CookieOptions PreferenceOptions(TimeProvider timeProvider) =>
        new()
        {
            HttpOnly = false,
            Secure = Secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            MaxAge = TimeSpan.FromSeconds(PreferenceMaxAgeSeconds),
            Expires = timeProvider.GetUtcNow().UtcDateTime.AddSeconds(PreferenceMaxAgeSeconds),
            IsEssential = true,
        };

    public CookieOptions ExpiredOptions(SameSiteMode sameSite, bool httpOnly) =>
        new()
        {
            HttpOnly = httpOnly,
            Secure = Secure,
            SameSite = sameSite,
            Path = "/",
            Expires = DateTimeOffset.UnixEpoch.UtcDateTime,
            IsEssential = true,
        };

    public void SetSession(HttpResponse response, string token, DateTimeOffset expiresAt) =>
        response.Cookies.Append(CookieNames.Session, token, SessionOptions(expiresAt));

    public void ClearSession(HttpResponse response) =>
        response.Cookies.Append(
            CookieNames.Session,
            string.Empty,
            ExpiredOptions(SameSiteMode.Lax, httpOnly: true));

    public void SetXsrfRequestToken(HttpResponse response, string requestToken) =>
        response.Cookies.Append(CookieNames.XsrfToken, requestToken, XsrfTokenOptions());

    public void SetLanguage(HttpResponse response, string language, TimeProvider timeProvider) =>
        response.Cookies.Append(CookieNames.Language, language, PreferenceOptions(timeProvider));

    public void SetTheme(HttpResponse response, string theme, TimeProvider timeProvider) =>
        response.Cookies.Append(CookieNames.Theme, theme, PreferenceOptions(timeProvider));

    public CookieSecurePolicy AntiforgerySecurePolicy =>
        Secure ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
}
