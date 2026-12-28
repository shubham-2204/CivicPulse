using System.Globalization;
using System.Security.Claims;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Enums;

namespace CivicPulse.Api.Security;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public long Id =>
        long.Parse(
            RequireClaim(ClaimTypes.NameIdentifier),
            CultureInfo.InvariantCulture);

    public UserRole Role =>
        UserRoleLiteral.FromLiteral(RequireClaim(ClaimTypes.Role));

    public string DisplayName => RequireClaim(ClaimTypes.Name);

    public Guid SessionId =>
        Guid.Parse(RequireClaim(SessionAuthenticationHandler.SessionIdClaimType));

    public Language Language =>
        LanguageLiteral.FromLiteral(RequireClaim("language"));

    public ThemePreference Theme =>
        ThemePreferenceLiteral.FromLiteral(RequireClaim("theme"));

    private string RequireClaim(string type)
    {
        var user = _httpContextAccessor.HttpContext?.User
            ?? throw new InvalidOperationException("No HttpContext is available.");
        if (user.Identity?.IsAuthenticated != true)
        {
            throw new InvalidOperationException("The current request is not authenticated.");
        }

        return user.FindFirstValue(type)
            ?? throw new InvalidOperationException($"Claim '{type}' is missing from the principal.");
    }
}
