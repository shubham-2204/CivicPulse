using CivicPulse.Api.Security;
using CivicPulse.Api.Session;
using CivicPulse.Application.Security;
using CivicPulse.Infrastructure.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CivicPulse.Api.Controllers;

/// <summary>API-02 session bootstrap (TRD §9.3).</summary>
[ApiController]
[Route("api/v1")]
public sealed class SessionController : ControllerBase
{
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

        var view = SessionViewFactory.Create(
            Request,
            _currentUser,
            sessionExpired,
            _maps.Value,
            _demo.Value.Enabled,
            _security.Value.SessionMinutes);

        Response.Headers.CacheControl = "no-store";
        return Ok(view);
    }
}
