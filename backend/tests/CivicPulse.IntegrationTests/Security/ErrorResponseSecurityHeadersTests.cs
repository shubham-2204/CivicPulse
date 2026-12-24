using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Security;

/// <summary>
/// Error responses must carry the same security headers as successful ones, whichever layer
/// (authorization, antiforgery, routing, use case or unhandled exception) produced them.
/// </summary>
[Collection("civicpulse-db")]
public sealed class ErrorResponseSecurityHeadersTests
{
    private const string ThrowHeader = "X-Test-Throw";
    private const string CitizenEmail = "headers-citizen@example.com";

    private readonly DatabaseFixture _fixture;

    public ErrorResponseSecurityHeadersTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public Task Validation_error_carries_security_headers()
        => AssertAsCitizenAsync(
            client => client.PutAsJsonAsync("/api/v1/profile", new { }, TestContext.Current.CancellationToken),
            HttpStatusCode.BadRequest,
            "VALIDATION_FAILED");

    [Fact]
    public async Task Sign_in_required_error_carries_security_headers()
    {
        await using var scope = await CreateScopeAsync();
        using var client = scope.Factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/profile", TestContext.Current.CancellationToken);

        await AssertErrorAsync(response, HttpStatusCode.Unauthorized, "AUTH_REQUIRED");
    }

    [Fact]
    public Task Role_refusal_carries_security_headers()
        => AssertAsCitizenAsync(
            client => client.GetAsync("/api/v1/officer/complaints", TestContext.Current.CancellationToken),
            HttpStatusCode.Forbidden,
            "ROLE_NOT_ALLOWED");

    [Fact]
    public Task Antiforgery_refusal_carries_security_headers()
        => AssertAsCitizenAsync(
            client =>
            {
                client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
                return client.PutAsJsonAsync("/api/v1/preferences", new { }, TestContext.Current.CancellationToken);
            },
            HttpStatusCode.Forbidden,
            "CSRF_INVALID");

    [Fact]
    public Task Missing_report_carries_security_headers()
        => AssertAsCitizenAsync(
            client => client.GetAsync("/api/v1/complaints/999999", TestContext.Current.CancellationToken),
            HttpStatusCode.NotFound,
            "REPORT_NOT_FOUND");

    [Fact]
    public Task Unmatched_route_carries_security_headers()
        => AssertAsCitizenAsync(
            client => client.GetAsync("/api/v1/no-such-endpoint", TestContext.Current.CancellationToken),
            HttpStatusCode.NotFound,
            expectedCode: null);

    [Fact]
    public async Task Refused_report_edit_carries_security_headers_and_allow_header()
    {
        await using var scope = await CreateScopeAsync();
        using var client = await SignInCitizenAsync(scope.Factory);
        var complaintId = await OfficerTestSupport.SubmitAsync(client, "Broken streetlight near park");
        await OfficerTestSupport.RefreshCsrfAsync(client);

        using var response = await client.PutAsJsonAsync(
            $"/api/v1/complaints/{complaintId}", new { }, TestContext.Current.CancellationToken);

        await AssertErrorAsync(response, HttpStatusCode.MethodNotAllowed, "EDIT_NOT_ALLOWED");
        Assert.Equal(["GET"], response.Content.Headers.Allow);
    }

    [Fact]
    public Task Unsupported_verb_carries_security_headers()
        => AssertAsCitizenAsync(
            client => client.DeleteAsync("/api/v1/health", TestContext.Current.CancellationToken),
            HttpStatusCode.MethodNotAllowed,
            expectedCode: null);

    [Fact]
    public async Task Status_conflict_carries_security_headers()
    {
        await using var scope = await CreateScopeAsync();
        using var client = await SignInCitizenAsync(scope.Factory);
        var complaintId = await OfficerTestSupport.SubmitAsync(client, "Overflowing drain on main road");
        await OfficerTestSupport.RefreshCsrfAsync(client);

        using var response = await client.PostAsync(
            $"/api/v1/complaints/{complaintId}/confirm", content: null, TestContext.Current.CancellationToken);

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "STATUS_CONFLICT");
    }

    [Fact]
    public async Task Unhandled_exception_carries_security_headers()
    {
        await using var scope = await CreateScopeAsync();
        await using var throwing = scope.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.Configure<MvcOptions>(options => options.Filters.Add(new ThrowOnMarkerHeaderFilter()))));
        using var client = throwing.CreateClient();
        client.DefaultRequestHeaders.Add(ThrowHeader, "1");

        using var response = await client.GetAsync("/api/v1/health", TestContext.Current.CancellationToken);

        await AssertErrorAsync(response, HttpStatusCode.InternalServerError, "INTERNAL_ERROR");
    }

    private async Task AssertAsCitizenAsync(
        Func<HttpClient, Task<HttpResponseMessage>> send,
        HttpStatusCode expectedStatus,
        string? expectedCode)
    {
        await using var scope = await CreateScopeAsync();
        using var client = await SignInCitizenAsync(scope.Factory);

        using var response = await send(client);

        await AssertErrorAsync(response, expectedStatus, expectedCode);
    }

    private async Task<ContentRootScope> CreateScopeAsync()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        var root = ContentRootApiFactory.CreateContentRoot(entryPageHtml: null);
        return new ContentRootScope(
            new ContentRootApiFactory(_fixture.ConnectionString, _fixture.TimeProvider, root),
            root);
    }

    private static async Task<HttpClient> SignInCitizenAsync(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(client, CitizenEmail);
        return client;
    }

    private static async Task AssertErrorAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string? expectedCode)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(
            expectedStatus == response.StatusCode,
            $"expected {(int)expectedStatus}, got {(int)response.StatusCode} {body}");

        if (expectedCode is not null)
        {
            using var problem = JsonDocument.Parse(body);
            Assert.Equal(expectedCode, problem.RootElement.GetProperty("code").GetString());
        }

        var csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'none'", csp, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", csp, StringComparison.Ordinal);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal(
            "geolocation=(self), camera=(self), microphone=(), payment=(), usb=()",
            response.Headers.GetValues("Permissions-Policy").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("same-origin", response.Headers.GetValues("Cross-Origin-Opener-Policy").Single());
        Assert.Equal("same-origin", response.Headers.GetValues("Cross-Origin-Resource-Policy").Single());
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }

    private sealed class ThrowOnMarkerHeaderFilter : IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.HttpContext.Request.Headers.ContainsKey(ThrowHeader))
            {
                throw new InvalidOperationException("Forced failure for error-response tests.");
            }
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }
    }

    private sealed class ContentRootScope : IAsyncDisposable
    {
        private readonly string _root;

        public ContentRootScope(ContentRootApiFactory factory, string root)
        {
            Factory = factory;
            _root = root;
        }

        public ContentRootApiFactory Factory { get; }

        public async ValueTask DisposeAsync()
        {
            await Factory.DisposeAsync();
            Directory.Delete(_root, recursive: true);
        }
    }
}
