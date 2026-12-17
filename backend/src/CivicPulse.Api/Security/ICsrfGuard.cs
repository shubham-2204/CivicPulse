namespace CivicPulse.Api.Security;

/// <summary>
/// Shared antiforgery wrapper (TRD §11.3). Failures become <c>403 CSRF_INVALID</c>.
/// </summary>
public interface ICsrfGuard
{
    Task EnsureValidAsync(HttpContext httpContext, CancellationToken cancellationToken = default);
}
