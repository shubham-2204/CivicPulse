using System.Globalization;
using System.Security.Claims;
using CivicPulse.Api.Contracts;
using CivicPulse.Infrastructure.Configuration;
using CivicPulse.Api.Security;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CivicPulse.Api.Controllers;

/// <summary>API-03 register, API-04 login, API-05 logout (TRD §9.3).</summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly RegisterCitizen _register;
    private readonly SignIn _signIn;
    private readonly SignOutSession _signOut;
    private readonly ICurrentUser _currentUser;
    private readonly ICsrfGuard _csrf;
    private readonly CookieWriter _cookies;
    private readonly AntiforgeryTokenIssuer _antiforgery;
    private readonly IOptions<SecurityOptions> _security;

    public AuthController(
        RegisterCitizen register,
        SignIn signIn,
        SignOutSession signOut,
        ICurrentUser currentUser,
        ICsrfGuard csrf,
        CookieWriter cookies,
        AntiforgeryTokenIssuer antiforgery,
        IOptions<SecurityOptions> security)
    {
        _register = register;
        _signIn = signIn;
        _signOut = signOut;
        _currentUser = currentUser;
        _csrf = csrf;
        _cookies = cookies;
        _antiforgery = antiforgery;
        _security = security;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        await _register.ExecuteAsync(
            request.DisplayName,
            request.Email,
            request.Password,
            request.PasswordConfirmation,
            _currentUser.IsAuthenticated,
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new RegisterResponse("SIGN_IN"));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _signIn.ExecuteAsync(
            request.Email,
            request.Password,
            _currentUser.IsAuthenticated,
            _security.Value.SessionMinutes,
            cancellationToken);

        HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(
                [
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        result.UserId.ToString(CultureInfo.InvariantCulture)),
                    new Claim(ClaimTypes.Role, result.Role),
                    new Claim(ClaimTypes.Name, result.DisplayName),
                    new Claim(SessionAuthenticationHandler.SessionIdClaimType, result.SessionId.ToString("D")),
                    new Claim("language", result.Language),
                    new Claim("theme", result.Theme),
                ],
                SessionAuthenticationHandler.SchemeName));

        _cookies.SetSession(Response, result.Token, result.ExpiresAt);
        _antiforgery.Issue(HttpContext);

        return Ok(new LoginResponse(new SessionUserView(result.DisplayName, result.Role, result.LandingPath)));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (_currentUser.IsAuthenticated)
        {
            await _csrf.EnsureValidAsync(HttpContext, cancellationToken);
            await _signOut.ExecuteAsync(_currentUser.SessionId, cancellationToken);
        }

        HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        _cookies.ClearSession(Response);
        _antiforgery.Issue(HttpContext);
        return NoContent();
    }
}
