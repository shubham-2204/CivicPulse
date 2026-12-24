using System.Text.Json;
using CivicPulse.Api.Middleware;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Api.Infrastructure;

/// <summary>Maps exceptions to RFC 9457 problem details with a stable code (TRD 22.3, 8.4).</summary>
public sealed partial class ProblemDetailsExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ProblemDetailsExceptionHandler> _logger;

    public ProblemDetailsExceptionHandler(ILogger<ProblemDetailsExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId = httpContext.Items[CorrelationIdMiddleware.ItemKey] as string
            ?? httpContext.TraceIdentifier;

        var (status, code, detail, errors) = Map(exception);
        Log(exception, status, code, correlationId);

        var problem = new ProblemDetails
        {
            Type = ProblemContract.TypeUri(code),
            Title = ProblemContract.TitleFor(code),
            Status = status,
            Detail = detail,
            Instance = httpContext.Request.Path,
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = correlationId;
        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json";
        if (status == StatusCodes.Status405MethodNotAllowed)
        {
            httpContext.Response.Headers["Allow"] = "GET";
        }

        await JsonSerializer.SerializeAsync(
            httpContext.Response.Body,
            problem,
            cancellationToken: cancellationToken);
        return true;
    }

    private static (int Status, string Code, string Detail, IReadOnlyDictionary<string, string[]>? Errors) Map(
        Exception exception)
    {
        switch (exception)
        {
            case ValidationException validation:
                return (
                    StatusCodes.Status400BadRequest,
                    validation.ErrorCode.Value,
                    ErrorCodes.GetRequired(validation.ErrorCode).EnglishDetail,
                    validation.Errors);

            case ForbiddenException forbidden:
                return (
                    StatusCodes.Status403Forbidden,
                    forbidden.ErrorCode.Value,
                    ErrorCodes.GetRequired(forbidden.ErrorCode).EnglishDetail,
                    null);

            case NotFoundException notFound:
                return (
                    StatusCodes.Status404NotFound,
                    notFound.ErrorCode.Value,
                    ErrorCodes.GetRequired(notFound.ErrorCode).EnglishDetail,
                    null);

            case ConflictException conflict:
                return (
                    StatusCodes.Status409Conflict,
                    conflict.ErrorCode.Value,
                    ErrorCodes.GetRequired(conflict.ErrorCode).EnglishDetail,
                    null);

            case MethodNotAllowedException methodNotAllowed:
                return (
                    StatusCodes.Status405MethodNotAllowed,
                    methodNotAllowed.ErrorCode.Value,
                    ErrorCodes.GetRequired(methodNotAllowed.ErrorCode).EnglishDetail,
                    null);

            case UnauthenticatedException unauthenticated:
                return (
                    StatusCodes.Status401Unauthorized,
                    unauthenticated.ErrorCode.Value,
                    ErrorCodes.GetRequired(unauthenticated.ErrorCode).EnglishDetail,
                    null);

            case BadHttpRequestException bad when bad.StatusCode == StatusCodes.Status413PayloadTooLarge:
                return (
                    StatusCodes.Status413PayloadTooLarge,
                    ErrorCodes.PayloadTooLarge.Code.Value,
                    ErrorCodes.PayloadTooLarge.EnglishDetail,
                    null);

            case JsonException:
            case InvalidDataException:
            case BadHttpRequestException:
                return (
                    StatusCodes.Status400BadRequest,
                    ErrorCodes.MalformedRequest.Code.Value,
                    ErrorCodes.MalformedRequest.EnglishDetail,
                    null);

            case Exception unavailable when MySqlErrorNumbers.MapsToServiceUnavailable(unavailable):
                return (
                    StatusCodes.Status503ServiceUnavailable,
                    ErrorCodes.ServiceUnavailable.Code.Value,
                    ErrorCodes.ServiceUnavailable.EnglishDetail,
                    null);

            case DbUpdateException database when MySqlErrorNumbers.MapsToInternalDatabaseError(database)
                || MySqlErrorNumbers.IsDuplicateKey(database):
                return (
                    StatusCodes.Status500InternalServerError,
                    ErrorCodes.InternalError.Code.Value,
                    ErrorCodes.InternalError.EnglishDetail,
                    null);

            default:
                return (
                    StatusCodes.Status500InternalServerError,
                    ErrorCodes.InternalError.Code.Value,
                    ErrorCodes.InternalError.EnglishDetail,
                    null);
        }
    }

    private void Log(Exception exception, int status, string code, string correlationId)
    {
        if (status is StatusCodes.Status400BadRequest
            or StatusCodes.Status401Unauthorized
            or StatusCodes.Status403Forbidden
            or StatusCodes.Status404NotFound
            or StatusCodes.Status405MethodNotAllowed
            or StatusCodes.Status409Conflict
            or StatusCodes.Status413PayloadTooLarge)
        {
            LogExpected(_logger, code, status);
            return;
        }

        if (status == StatusCodes.Status503ServiceUnavailable)
        {
            LogUnavailable(_logger, code, correlationId);
            return;
        }

        LogUnexpected(_logger, exception, code, correlationId);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Handled application error {Code} ({Status})")]
    private static partial void LogExpected(ILogger logger, string code, int status);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Service unavailable ({Code}) correlation {CorrelationId}")]
    private static partial void LogUnavailable(ILogger logger, string code, string correlationId);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "Unhandled exception ({Code}) correlation {CorrelationId}")]
    private static partial void LogUnexpected(ILogger logger, Exception exception, string code, string correlationId);
}
