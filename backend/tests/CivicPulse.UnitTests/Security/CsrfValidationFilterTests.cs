using CivicPulse.Api.Security;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using NSubstitute;

namespace CivicPulse.UnitTests.Security;

public sealed class CsrfValidationFilterTests
{
    [Theory]
    [Trait("Req", "IMP-072")]
    [InlineData("GET")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    [InlineData("TRACE")]
    public async Task SafeMethods_SkipGuard(string method)
    {
        var guard = Substitute.For<ICsrfGuard>();
        var filter = new CsrfValidationFilter(guard);
        var context = CreateContext(method);

        await filter.OnAuthorizationAsync(context);

        await guard.DidNotReceiveWithAnyArgs()
            .EnsureValidAsync(default!, TestContext.Current.CancellationToken);
    }

    [Theory]
    [Trait("Req", "IMP-072")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task UnsafeMethods_CallGuard(string method)
    {
        var guard = Substitute.For<ICsrfGuard>();
        var filter = new CsrfValidationFilter(guard);
        var context = CreateContext(method);

        await filter.OnAuthorizationAsync(context);

        await guard.Received(1).EnsureValidAsync(
            context.HttpContext,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Req", "IMP-072")]
    public async Task IgnoreAntiforgeryToken_SkipsGuard()
    {
        var guard = Substitute.For<ICsrfGuard>();
        var filter = new CsrfValidationFilter(guard);
        var context = CreateContext("POST");
        context.Filters.Add(new IgnoreAntiforgeryTokenAttribute());

        await filter.OnAuthorizationAsync(context);

        await guard.DidNotReceiveWithAnyArgs()
            .EnsureValidAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    [Trait("Req", "IMP-072")]
    public async Task GuardFailure_PropagatesForbidden()
    {
        var guard = Substitute.For<ICsrfGuard>();
        guard.EnsureValidAsync(Arg.Any<HttpContext>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new ForbiddenException(ErrorCodes.CsrfInvalid));
        var filter = new CsrfValidationFilter(guard);
        var context = CreateContext("POST");

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => filter.OnAuthorizationAsync(context));
        Assert.Equal(ErrorCodes.CsrfInvalid.Code, exception.ErrorCode);
    }

    private static AuthorizationFilterContext CreateContext(string method)
    {
        var http = new DefaultHttpContext();
        http.Request.Method = method;
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor());
        return new AuthorizationFilterContext(action, new List<IFilterMetadata>());
    }
}
