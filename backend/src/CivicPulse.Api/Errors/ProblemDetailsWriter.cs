using System.Text.Json;
using CivicPulse.Api.Middleware;
using CivicPulse.Domain.Errors;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Errors;

/// <summary>Writes the RFC 9457 problem body used by every API error path.</summary>
internal static class ProblemDetailsWriter
{
    public static async Task WriteAsync(
        HttpContext context,
        int status,
        string code,
        string detail,
        IReadOnlyDictionary<string, string[]>? errors,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var correlationId = context.Items[CorrelationIdMiddleware.ItemKey] as string
            ?? context.TraceIdentifier;

        var problem = new ProblemDetails
        {
            Type = ProblemContract.TypeUri(code),
            Title = ProblemContract.TitleFor(code),
            Status = status,
            Detail = detail,
            Instance = context.Request.Path,
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = correlationId;
        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        if (status == StatusCodes.Status405MethodNotAllowed)
        {
            context.Response.Headers["Allow"] = "GET";
        }

        await JsonSerializer.SerializeAsync(
            context.Response.Body,
            problem,
            cancellationToken: cancellationToken);
    }

    public static Task WriteAsync(
        HttpContext context,
        int status,
        ErrorEntry entry,
        CancellationToken cancellationToken) =>
        WriteAsync(
            context,
            status,
            entry.Code.Value,
            entry.EnglishDetail,
            errors: null,
            cancellationToken);
}
