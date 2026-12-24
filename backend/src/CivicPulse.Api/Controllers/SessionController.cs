using CivicPulse.Api.Contracts;
using CivicPulse.Infrastructure.Configuration;
using CivicPulse.Api.Security;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Community;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Insights;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Security;
using CivicPulse.Application.Validation;
using CivicPulse.Domain;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Imaging;
using CivicPulse.Infrastructure.Seeding;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CivicPulse.Api.Controllers;

/// <summary>API-02 session bootstrap (TRD §9.3).</summary>
[ApiController]
[Route("api/v1")]
public sealed class SessionController : ControllerBase
{
    public const string DemoPassword = DemoCredentials.Password;

    private readonly ICurrentUser _currentUser;
    private readonly AntiforgeryTokenIssuer _antiforgery;
    private readonly CookieWriter _cookies;
    private readonly IOptions<MapsOptions> _maps;
    private readonly IOptions<DemoOptions> _demo;
    private readonly IOptions<SecurityOptions> _security;

    public SessionController(
        ICurrentUser currentUser,
        AntiforgeryTokenIssuer antiforgery,
        CookieWriter cookies,
        IOptions<MapsOptions> maps,
        IOptions<DemoOptions> demo,
        IOptions<SecurityOptions> security)
    {
        _currentUser = currentUser;
        _antiforgery = antiforgery;
        _cookies = cookies;
        _maps = maps;
        _demo = demo;
        _security = security;
    }

    [HttpGet("session")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetSession()
    {
        var sessionExpired = HttpContext.Items.ContainsKey(SessionItems.SessionRejected);
        if (sessionExpired)
        {
            _cookies.ClearSession(Response);
        }

        _antiforgery.Issue(HttpContext);

        var authenticated = _currentUser.IsAuthenticated;
        SessionUserView? user = null;
        var language = LanguageLiteral.ToLiteral(Language.English);
        var theme = ThemePreferenceLiteral.ToLiteral(ThemePreference.System);

        if (Request.Cookies.TryGetValue(CookieNames.Language, out var langCookie)
            && LanguageLiteral.All.Contains(langCookie))
        {
            language = langCookie;
        }

        if (Request.Cookies.TryGetValue(CookieNames.Theme, out var themeCookie)
            && ThemePreferenceLiteral.All.Contains(themeCookie))
        {
            theme = themeCookie;
        }

        if (authenticated)
        {
            user = new SessionUserView(
                _currentUser.DisplayName,
                UserRoleLiteral.ToLiteral(_currentUser.Role),
                LandingPaths.For(_currentUser.Role));

            // Cookie wins over profile (TA-07).
            if (!Request.Cookies.ContainsKey(CookieNames.Language)
                || !LanguageLiteral.All.Contains(Request.Cookies[CookieNames.Language]!))
            {
                language = LanguageLiteral.ToLiteral(_currentUser.Language);
            }

            if (!Request.Cookies.ContainsKey(CookieNames.Theme)
                || !ThemePreferenceLiteral.All.Contains(Request.Cookies[CookieNames.Theme]!))
            {
                theme = ThemePreferenceLiteral.ToLiteral(_currentUser.Theme);
            }
        }

        var maps = _maps.Value;
        var view = new SessionView(
            Authenticated: authenticated,
            SessionExpired: sessionExpired,
            User: user,
            Preferences: new SessionPreferencesView(language, theme),
            City: new SessionCityView(
                CityDefaults.Name,
                new SessionCentreView(CityDefaults.CentreLatitude, CityDefaults.CentreLongitude),
                CommunityArea.RadiusKmDefault),
            Maps: new SessionMapsView(
                new SessionMapLayerView(maps.Street.UrlTemplate, maps.Street.Attribution, maps.Street.MaxZoom),
                new SessionMapLayerView(maps.Satellite.UrlTemplate, maps.Satellite.Attribution, maps.Satellite.MaxZoom)),
            Limits: BuildLimits(_security.Value.SessionMinutes),
            Demo: _demo.Value.Enabled ? BuildDemo() : null);

        Response.Headers.CacheControl = "no-store";
        return Ok(view);
    }

    private static SessionDemoView BuildDemo() =>
        new(
            DemoPassword,
            [
                new SessionDemoAccountView("CITIZEN", "citizen@demo.civicpulse.invalid"),
                new SessionDemoAccountView("OFFICER", "officer@demo.civicpulse.invalid"),
                new SessionDemoAccountView("ADMINISTRATOR", "admin@demo.civicpulse.invalid"),
            ]);

    private static SessionLimitsView BuildLimits(int sessionMinutes) =>
        new(
            DomainLimits.TitleMinLength,
            DomainLimits.TitleMaxLength,
            DomainLimits.DescriptionMinLength,
            DomainLimits.DescriptionMaxLength,
            DomainLimits.AddressMinLength,
            DomainLimits.AddressMaxLength,
            DomainLimits.NoteMinLength,
            DomainLimits.NoteMaxLength,
            ListQuery.PageSize,
            ListQuery.PageMax,
            ExportComplaintsCsv.MaxRows,
            CommunityWindow.MostRecentComplaints,
            CommunityWindow.MaxIssueCards,
            GetInsights.OpenWorkMax,
            SkiaImageSanitizer.PhotoMaxBytes,
            SkiaImageSanitizer.PhotoMaxSidePixels,
            SkiaImageSanitizer.PhotoMaxTotalPixels,
            CommunityArea.RadiusKmMin,
            CommunityArea.RadiusKmMax,
            CommunityArea.RadiusKmDefault,
            DomainLimits.DuplicateSuggestionRadiusMeters,
            DomainLimits.DuplicateLinkRadiusMeters,
            sessionMinutes,
            PasswordRule.MinLength,
            PasswordRule.MaxLength,
            PasswordRule.MaxUtf8Bytes,
            ZoneResolver.ZoneRadiusMeters,
            ReverseGeocode.FallbackRadiusMeters,
            DomainLimits.EarthRadiusMeters);
}
