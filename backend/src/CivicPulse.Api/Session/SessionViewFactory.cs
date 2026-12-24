using CivicPulse.Api.Contracts;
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
using CivicPulse.Infrastructure.Configuration;
using CivicPulse.Infrastructure.Imaging;
using CivicPulse.Infrastructure.Seeding;

namespace CivicPulse.Api.Session;

/// <summary>Builds the API-02 session bootstrap payload (TRD §9.3).</summary>
internal static class SessionViewFactory
{
    public static SessionView Create(
        HttpRequest request,
        ICurrentUser currentUser,
        bool sessionExpired,
        MapsOptions maps,
        bool demoEnabled,
        int sessionMinutes)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(maps);

        var authenticated = currentUser.IsAuthenticated;
        SessionUserView? user = null;
        var language = LanguageLiteral.ToLiteral(Language.English);
        var theme = ThemePreferenceLiteral.ToLiteral(ThemePreference.System);

        if (request.Cookies.TryGetValue(CookieNames.Language, out var langCookie)
            && LanguageLiteral.All.Contains(langCookie))
        {
            language = langCookie;
        }

        if (request.Cookies.TryGetValue(CookieNames.Theme, out var themeCookie)
            && ThemePreferenceLiteral.All.Contains(themeCookie))
        {
            theme = themeCookie;
        }

        if (authenticated)
        {
            user = new SessionUserView(
                currentUser.DisplayName,
                UserRoleLiteral.ToLiteral(currentUser.Role),
                LandingPaths.For(currentUser.Role));

            // Cookie wins over profile (TA-07).
            if (!request.Cookies.ContainsKey(CookieNames.Language)
                || !LanguageLiteral.All.Contains(request.Cookies[CookieNames.Language]!))
            {
                language = LanguageLiteral.ToLiteral(currentUser.Language);
            }

            if (!request.Cookies.ContainsKey(CookieNames.Theme)
                || !ThemePreferenceLiteral.All.Contains(request.Cookies[CookieNames.Theme]!))
            {
                theme = ThemePreferenceLiteral.ToLiteral(currentUser.Theme);
            }
        }

        return new SessionView(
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
            Limits: BuildLimits(sessionMinutes),
            Demo: demoEnabled ? BuildDemo() : null);
    }

    private static SessionDemoView BuildDemo() =>
        new(
            DemoCredentials.Password,
            [
                new SessionDemoAccountView("CITIZEN", DemoDataSeeder.CitizenEmail),
                new SessionDemoAccountView("OFFICER", DemoDataSeeder.OfficerEmail),
                new SessionDemoAccountView("ADMINISTRATOR", DemoDataSeeder.AdministratorEmail),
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
