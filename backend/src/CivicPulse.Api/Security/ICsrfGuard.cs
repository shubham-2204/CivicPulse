namespace CivicPulse.Api.Security;

/// <summary>
/// Shared antiforgery wrapper. Failures become <c>403 CSRF_INVALID</c>. Sign-out skips the global filter and must check CSRF before the session is revoked.
/// </summary>
public interface ICsrfGuard
{
    Task EnsureValidAsync(HttpContext httpContext, CancellationToken cancellationToken = default);
}
