using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Accounts;

public sealed class SetPreferences
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public SetPreferences(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<PreferencesResult> ExecuteAsync(
        string? language,
        string? theme,
        string? next,
        long? authenticatedUserId,
        CancellationToken cancellationToken = default)
    {
        Language? languageValue = null;
        if (!string.IsNullOrWhiteSpace(language) && LanguageLiteral.All.Contains(language))
        {
            languageValue = LanguageLiteral.FromLiteral(language);
        }

        ThemePreference? themeValue = null;
        if (!string.IsNullOrWhiteSpace(theme) && ThemePreferenceLiteral.All.Contains(theme))
        {
            themeValue = ThemePreferenceLiteral.FromLiteral(theme);
        }

        string effectiveLanguage = languageValue is null
            ? LanguageLiteral.ToLiteral(Language.English)
            : LanguageLiteral.ToLiteral(languageValue.Value);
        string effectiveTheme = themeValue is null
            ? ThemePreferenceLiteral.ToLiteral(ThemePreference.System)
            : ThemePreferenceLiteral.ToLiteral(themeValue.Value);

        if (authenticatedUserId is not null)
        {
            var user = await _db.Users.SingleAsync(row => row.Id == authenticatedUserId.Value, cancellationToken);
            user.SetPreferences(languageValue, themeValue, _timeProvider.GetUtcNow().UtcDateTime);
            await _db.SaveChangesAsync(cancellationToken);

            effectiveLanguage = LanguageLiteral.ToLiteral(user.Language);
            effectiveTheme = ThemePreferenceLiteral.ToLiteral(user.Theme);

            // Cookie still wins for the response when a valid cookie value was requested.
            if (languageValue is not null)
            {
                effectiveLanguage = LanguageLiteral.ToLiteral(languageValue.Value);
            }

            if (themeValue is not null)
            {
                effectiveTheme = ThemePreferenceLiteral.ToLiteral(themeValue.Value);
            }
        }
        else
        {
            // Anonymous: only return values that were accepted; missing stays default for response shape.
            if (languageValue is null)
            {
                effectiveLanguage = LanguageLiteral.ToLiteral(Language.English);
            }

            if (themeValue is null)
            {
                effectiveTheme = ThemePreferenceLiteral.ToLiteral(ThemePreference.System);
            }
        }

        return new PreferencesResult(
            Language: effectiveLanguage,
            Theme: effectiveTheme,
            ReturnPath: SafePath.Resolve(next),
            AppliedLanguage: languageValue is not null,
            AppliedTheme: themeValue is not null);
    }
}

public sealed record PreferencesResult(
    string Language,
    string Theme,
    string ReturnPath,
    bool AppliedLanguage,
    bool AppliedTheme);
