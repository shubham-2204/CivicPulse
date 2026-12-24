using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Antiforgery;

namespace CivicPulse.Api.Security;

public sealed class AntiforgeryCsrfGuard : ICsrfGuard
{
    private readonly IAntiforgery _antiforgery;

    public AntiforgeryCsrfGuard(IAntiforgery antiforgery)
    {
        _antiforgery = antiforgery;
    }

    public async Task EnsureValidAsync(HttpContext httpContext, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        _ = cancellationToken;

        try
        {
            await _antiforgery.ValidateRequestAsync(httpContext);
        }
        catch (AntiforgeryValidationException)
        {
            throw new ForbiddenException(ErrorCodes.CsrfInvalid);
        }
    }
}
