using CivicPulse.Api.Contracts;
using CivicPulse.Api.Security;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-06 language and theme switch (TRD §9.3).</summary>
[ApiController]
[Route("api/v1")]
public sealed class PreferencesController : ControllerBase
{
    private readonly SetPreferences _setPreferences;
    private readonly ICurrentUser _currentUser;
    private readonly CookieWriter _cookies;
    private readonly TimeProvider _timeProvider;

    public PreferencesController(
        SetPreferences setPreferences,
        ICurrentUser currentUser,
        CookieWriter cookies,
        TimeProvider timeProvider)
    {
        _setPreferences = setPreferences;
        _currentUser = currentUser;
        _cookies = cookies;
        _timeProvider = timeProvider;
    }

    [HttpPut("preferences")]
    [AllowAnonymous]
    public async Task<IActionResult> Put(
        [FromBody] PreferencesRequest request,
        CancellationToken cancellationToken)
    {
        long? userId = _currentUser.IsAuthenticated ? _currentUser.Id : null;
        var result = await _setPreferences.ExecuteAsync(
            request.Language,
            request.Theme,
            request.Next,
            userId,
            cancellationToken);

        var language = result.Language;
        var theme = result.Theme;

        // Preserve existing cookies when the request omitted or ignored a field (anonymous).
        if (!_currentUser.IsAuthenticated)
        {
            if (!result.AppliedLanguage
                && Request.Cookies.TryGetValue(CookieNames.Language, out var existingLang)
                && LanguageLiteral.All.Contains(existingLang))
            {
                language = existingLang;
            }

            if (!result.AppliedTheme
                && Request.Cookies.TryGetValue(CookieNames.Theme, out var existingTheme)
                && ThemePreferenceLiteral.All.Contains(existingTheme))
            {
                theme = existingTheme;
            }
        }

        if (result.AppliedLanguage)
        {
            _cookies.SetLanguage(Response, language, _timeProvider);
        }

        if (result.AppliedTheme)
        {
            _cookies.SetTheme(Response, theme, _timeProvider);
        }

        return Ok(new PreferencesResponse(language, theme, result.ReturnPath));
    }
}
