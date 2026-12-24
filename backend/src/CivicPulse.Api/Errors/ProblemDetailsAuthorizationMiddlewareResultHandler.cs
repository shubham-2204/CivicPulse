using CivicPulse.Domain.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace CivicPulse.Api.Errors;

/// <summary>
/// Maps challenge/forbid to AUTH_REQUIRED / ROLE_NOT_ALLOWED problem details (TRD §10.2–10.3).
/// </summary>
public sealed class ProblemDetailsAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
        {
            await ProblemDetailsWriter.WriteAsync(
                context,
                StatusCodes.Status401Unauthorized,
                ErrorCodes.AuthRequired,
                context.RequestAborted);
            return;
        }

        if (authorizeResult.Forbidden)
        {
            await ProblemDetailsWriter.WriteAsync(
                context,
                StatusCodes.Status403Forbidden,
                ErrorCodes.RoleNotAllowed,
                context.RequestAborted);
            return;
        }

        await _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
