using System.Text.Json;
using CivicPulse.Api.Infrastructure;
using CivicPulse.Api.Middleware;
using CivicPulse.Domain;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace CivicPulse.UnitTests.Api;

public sealed class ProblemDetailsExceptionHandlerTests
{
    private readonly ProblemDetailsExceptionHandler _handler = new(
        new MessageCatalogue(),
        NullLogger<ProblemDetailsExceptionHandler>.Instance);

    [Theory]
    [InlineData(typeof(ValidationException), StatusCodes.Status400BadRequest, "VALIDATION_FAILED")]
    [InlineData(typeof(ForbiddenException), StatusCodes.Status403Forbidden, "ROLE_NOT_ALLOWED")]
    [InlineData(typeof(NotFoundException), StatusCodes.Status404NotFound, "REPORT_NOT_FOUND")]
    [InlineData(typeof(ConflictException), StatusCodes.Status409Conflict, "STATUS_CONFLICT")]
    [InlineData(typeof(MethodNotAllowedException), StatusCodes.Status405MethodNotAllowed, "EDIT_NOT_ALLOWED")]
    [InlineData(typeof(UnauthenticatedException), StatusCodes.Status401Unauthorized, "AUTH_REQUIRED")]
    [Trait("Req", "TRD-22.3")]
    public async Task TryHandle_MapsAppExceptionClasses(Type exceptionType, int status, string code)
    {
        var exception = Create(exceptionType, code);
        var context = CreateContext();

        var handled = await _handler.TryHandleAsync(context, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(status, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        var root = document.RootElement;
        Assert.Equal(code, root.GetProperty("code").GetString());
        Assert.Equal($"urn:civicpulse:error:{code}", root.GetProperty("type").GetString());
        Assert.Equal("corr-test-001", root.GetProperty("traceId").GetString());
        Assert.False(root.TryGetProperty("stackTrace", out _));
        var json = root.ToString();
        Assert.DoesNotContain("SELECT", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("C:\\", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Req", "TRD-22.3")]
    public async Task TryHandle_PayloadTooLarge_Maps413()
    {
        var context = CreateContext();
        var exception = new BadHttpRequestException("too large", StatusCodes.Status413PayloadTooLarge);

        await _handler.TryHandleAsync(context, exception, CancellationToken.None);

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("PAYLOAD_TOO_LARGE", document.RootElement.GetProperty("code").GetString());
        Assert.Equal("urn:civicpulse:error:PAYLOAD_TOO_LARGE", document.RootElement.GetProperty("type").GetString());
        Assert.Equal("We could not complete that action", document.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public async Task TryHandle_ReportNotFound_UsesActionTitleNotPageNotFound()
    {
        var context = CreateContext();
        await _handler.TryHandleAsync(
            context,
            new NotFoundException(ErrorCodes.ReportNotFound),
            CancellationToken.None);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(
            context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:civicpulse:error:REPORT_NOT_FOUND", document.RootElement.GetProperty("type").GetString());
        Assert.Equal("We could not complete that action", document.RootElement.GetProperty("title").GetString());
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Items[CorrelationIdMiddleware.ItemKey] = "corr-test-001";
        return context;
    }

    private static Exception Create(Type type, string code)
    {
        var errorCode = new ErrorCode(code);
        if (type == typeof(ValidationException))
        {
            return new ValidationException(errorCode);
        }

        if (type == typeof(ForbiddenException))
        {
            return new ForbiddenException(errorCode);
        }

        if (type == typeof(NotFoundException))
        {
            return new NotFoundException(errorCode);
        }

        if (type == typeof(ConflictException))
        {
            return new ConflictException(errorCode);
        }

        if (type == typeof(UnauthenticatedException))
        {
            return new UnauthenticatedException(errorCode);
        }

        if (type == typeof(MethodNotAllowedException))
        {
            return new MethodNotAllowedException(errorCode);
        }

        throw new InvalidOperationException(type.FullName);
    }
}
