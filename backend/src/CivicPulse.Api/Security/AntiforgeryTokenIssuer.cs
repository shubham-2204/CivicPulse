using Microsoft.AspNetCore.Antiforgery;

namespace CivicPulse.Api.Security;

/// <summary>
/// Issues cp_af (framework) and the readable XSRF-TOKEN cookie (TRD §11.3).
/// </summary>
public sealed class AntiforgeryTokenIssuer
{
    private readonly IAntiforgery _antiforgery;
    private readonly CookieWriter _cookies;

    public AntiforgeryTokenIssuer(IAntiforgery antiforgery, CookieWriter cookies)
    {
        _antiforgery = antiforgery;
        _cookies = cookies;
    }

    public void Issue(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        var tokens = _antiforgery.GetAndStoreTokens(httpContext);
        if (!string.IsNullOrEmpty(tokens.RequestToken))
        {
            _cookies.SetXsrfRequestToken(httpContext.Response, tokens.RequestToken);
        }
    }
}
