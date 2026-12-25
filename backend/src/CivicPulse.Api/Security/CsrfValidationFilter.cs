using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CivicPulse.Api.Security;

/// <summary>
/// Global authorisation-stage CSRF filter. Runs after authentication and authorisation, before model binding.
/// </summary>
public sealed class CsrfValidationFilter : IAsyncAuthorizationFilter, IOrderedFilter
{
    private readonly ICsrfGuard _csrfGuard;

    public CsrfValidationFilter(ICsrfGuard csrfGuard)
    {
        _csrfGuard = csrfGuard;
    }

    /// <summary>Highest Order among app authorisation filters so this runs last in that stage.</summary>
    public int Order => int.MaxValue;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (HasIgnoreAntiforgeryToken(context))
        {
            return;
        }

        if (IsSafeMethod(context.HttpContext.Request.Method))
        {
            return;
        }

        await _csrfGuard.EnsureValidAsync(context.HttpContext, context.HttpContext.RequestAborted);
    }

    internal static bool IsSafeMethod(string method) =>
        HttpMethods.IsGet(method)
        || HttpMethods.IsHead(method)
        || HttpMethods.IsOptions(method)
        || HttpMethods.IsTrace(method);

    private static bool HasIgnoreAntiforgeryToken(AuthorizationFilterContext context) =>
        context.Filters.OfType<IgnoreAntiforgeryTokenAttribute>().Any()
        || context.ActionDescriptor.EndpointMetadata.OfType<IgnoreAntiforgeryTokenAttribute>().Any();
}
