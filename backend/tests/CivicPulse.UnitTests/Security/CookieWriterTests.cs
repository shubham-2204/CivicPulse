using CivicPulse.Api.Security;
using CivicPulse.Infrastructure.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace CivicPulse.UnitTests.Security;

public sealed class CookieWriterTests
{
    [Fact]
    [Trait("Req", "IMP-071")]
    public void SessionCookie_HasTrdAttributes()
    {
        var writer = Create(cookieSecure: true);
        var expires = new DateTimeOffset(2026, 1, 1, 12, 30, 0, TimeSpan.Zero);
        var options = writer.SessionOptions(expires);

        Assert.True(options.HttpOnly);
        Assert.True(options.Secure);
        Assert.Equal(SameSiteMode.Lax, options.SameSite);
        Assert.Equal("/", options.Path);
        Assert.Equal(expires.UtcDateTime, options.Expires);
        Assert.Null(options.Domain);
    }

    [Fact]
    [Trait("Req", "IMP-071")]
    public void AntiforgeryAndXsrf_AreStrictSessionCookies()
    {
        var writer = Create(cookieSecure: true);
        var af = writer.AntiforgeryCookieOptions();
        var xsrf = writer.XsrfTokenOptions();

        Assert.True(af.HttpOnly);
        Assert.False(xsrf.HttpOnly);
        Assert.Equal(SameSiteMode.Strict, af.SameSite);
        Assert.Equal(SameSiteMode.Strict, xsrf.SameSite);
        Assert.Null(af.Expires);
        Assert.Null(af.MaxAge);
        Assert.Null(xsrf.Expires);
        Assert.Null(xsrf.MaxAge);
        Assert.Equal(CookieSecurePolicy.Always, writer.AntiforgerySecurePolicy);
    }

    [Fact]
    [Trait("Req", "IMP-071")]
    [Trait("Req", "TD-34")]
    public void PreferenceCookies_LiveOneYear()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var writer = Create(cookieSecure: false);
        var options = writer.PreferenceOptions(clock);

        Assert.False(options.HttpOnly);
        Assert.False(options.Secure);
        Assert.Equal(SameSiteMode.Lax, options.SameSite);
        Assert.Equal(TimeSpan.FromSeconds(CookieWriter.PreferenceMaxAgeSeconds), options.MaxAge);
        Assert.Equal(CookieSecurePolicy.SameAsRequest, writer.AntiforgerySecurePolicy);
    }

    [Fact]
    [Trait("Req", "IMP-071")]
    public void CookieNames_MatchTrd()
    {
        Assert.Equal("cp_session", CookieNames.Session);
        Assert.Equal("cp_af", CookieNames.Antiforgery);
        Assert.Equal("XSRF-TOKEN", CookieNames.XsrfToken);
        Assert.Equal("cp_lang", CookieNames.Language);
        Assert.Equal("cp_theme", CookieNames.Theme);
    }

    private static CookieWriter Create(bool cookieSecure) =>
        new(Options.Create(new SecurityOptions { CookieSecure = cookieSecure, SessionMinutes = 30 }));
}
