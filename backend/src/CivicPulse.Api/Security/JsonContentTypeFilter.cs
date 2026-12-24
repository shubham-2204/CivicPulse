using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CivicPulse.Api.Security;

/// <summary>
/// Unsafe JSON endpoints require application/json (TRD §11.3); unsupported types → MALFORMED_REQUEST.
/// </summary>
public sealed class JsonContentTypeFilter : IAsyncResourceFilter, IOrderedFilter
{
    public int Order => 0;

    public async Task OnResourceExecutionAsync(
        ResourceExecutingContext context,
        ResourceExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (!CsrfValidationFilter.IsSafeMethod(context.HttpContext.Request.Method))
        {
            var contentType = context.HttpContext.Request.ContentType;
            if (!string.IsNullOrEmpty(contentType)
                && !contentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase)
                && !contentType.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(ErrorCodes.MalformedRequest);
            }
        }

        await next();
    }
}
