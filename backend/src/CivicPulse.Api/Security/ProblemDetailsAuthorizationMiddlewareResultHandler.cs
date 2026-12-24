using System.Text.Json;
using CivicPulse.Api.Infrastructure;
using CivicPulse.Api.Middleware;
using CivicPulse.Domain;
using CivicPulse.Domain.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace CivicPulse.Api.Security;

/// <summary>
/// Maps challenge/forbid to AUTH_REQUIRED / ROLE_NOT_ALLOWED problem details (TRD §10.2–10.3).
/// </summary>
public sealed class ProblemDetailsAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();
    private readonly MessageCatalogue _catalogue;
    private readonly JsonSerializerOptions _json;

    public ProblemDetailsAuthorizationMiddlewareResultHandler(MessageCatalogue catalogue)
    {
        _catalogue = catalogue;
        _json = new JsonSerializerOptions();
        JsonConfiguration.Apply(_json);
    }

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status401Unauthorized,
                ErrorCodes.AuthRequired,
                "Sign in required");
            return;
        }

        if (authorizeResult.Forbidden)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status403Forbidden,
                ErrorCodes.RoleNotAllowed,
                "This page needs a different permission");
            return;
        }

        await _default.HandleAsync(next, context, policy, authorizeResult);
    }

    private async Task WriteProblemAsync(
        HttpContext context,
        int status,
        ErrorEntry entry,
        string title)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.ItemKey] as string
            ?? context.TraceIdentifier;

        var problem = new Dictionary<string, object?>
        {
            ["type"] = ProblemContract.TypeUri(entry.Code.Value),
            ["title"] = title,
            ["status"] = status,
            ["detail"] = _catalogue.GetEnglishDetail(entry.Code),
            ["instance"] = context.Request.Path.Value,
            ["code"] = entry.Code.Value,
            ["traceId"] = correlationId,
        };

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await JsonSerializer.SerializeAsync(context.Response.Body, problem, _json, context.RequestAborted);
    }
}
