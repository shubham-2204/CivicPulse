using CivicPulse.Domain.Errors;
using Microsoft.AspNetCore.Routing.Patterns;

namespace CivicPulse.Api.Errors;

/// <summary>
/// Answers unmatched <c>/api</c> requests with PAGE_NOT_FOUND, whether or not the SPA is present.
/// Runs before authorization so anonymous callers receive 404 rather than AUTH_REQUIRED.
/// A known API path with an unsupported verb still returns 405.
/// </summary>
public sealed class UnknownApiNotFoundMiddleware
{
    private const string MethodNotAllowedDisplayName = "405 HTTP Method Not Supported";

    private readonly RequestDelegate _next;
    private readonly EndpointDataSource _endpoints;

    public UnknownApiNotFoundMiddleware(RequestDelegate next, EndpointDataSource endpoints)
    {
        _next = next;
        _endpoints = endpoints;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            && ShouldWriteNotFound(context))
        {
            await ProblemDetailsWriter.WriteAsync(
                context,
                StatusCodes.Status404NotFound,
                ErrorCodes.PageNotFound,
                context.RequestAborted);
            return;
        }

        await _next(context);
    }

    private bool ShouldWriteNotFound(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint is null || IsSpaEndpoint(endpoint))
        {
            return true;
        }

        return IsMethodNotAllowed(endpoint) && !ApiEndpointMatchesPath(context.Request.Path);
    }

    private bool ApiEndpointMatchesPath(PathString path)
    {
        foreach (var endpoint in _endpoints.Endpoints)
        {
            if (endpoint is not RouteEndpoint route)
            {
                continue;
            }

            var raw = route.RoutePattern.RawText;
            if (raw is null
                || !raw.TrimStart('/').StartsWith("api", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (PathMatches(route.RoutePattern, path))
            {
                return true;
            }
        }

        return false;
    }

    private static bool PathMatches(RoutePattern pattern, PathString path)
    {
        var request = (path.Value ?? string.Empty).Trim('/');
        var requestSegments = request.Length == 0
            ? []
            : request.Split('/', StringSplitOptions.None);
        var patternSegments = pattern.PathSegments;
        if (requestSegments.Length != patternSegments.Count)
        {
            return false;
        }

        for (var i = 0; i < patternSegments.Count; i++)
        {
            if (!SegmentMatches(patternSegments[i], requestSegments[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SegmentMatches(RoutePatternPathSegment segment, string requestSegment)
    {
        if (segment.Parts.Count != 1)
        {
            return false;
        }

        var part = segment.Parts[0];
        if (part is RoutePatternLiteralPart literal)
        {
            return string.Equals(literal.Content, requestSegment, StringComparison.OrdinalIgnoreCase);
        }

        if (part is not RoutePatternParameterPart parameter || requestSegment.Length == 0)
        {
            return false;
        }

        foreach (var policy in parameter.ParameterPolicies)
        {
            if (string.Equals(policy.Content, "long", StringComparison.OrdinalIgnoreCase)
                && !long.TryParse(requestSegment, out _))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsSpaEndpoint(Endpoint endpoint)
    {
        if (endpoint is not RouteEndpoint route)
        {
            return false;
        }

        var raw = route.RoutePattern.RawText ?? string.Empty;
        return !raw.Contains("api", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsMethodNotAllowed(Endpoint endpoint) =>
        string.Equals(endpoint.DisplayName, MethodNotAllowedDisplayName, StringComparison.Ordinal);
}
