using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Api.Security;
using CivicPulse.IntegrationTests.Persistence;

namespace CivicPulse.IntegrationTests.Security;

/// <summary>Cookie attributes, CSRF refusal order, and problem-details safety on the session API.</summary>
[Collection("civicpulse-db")]
public sealed class SecurityBaselineTests
{
    private readonly DatabaseFixture _fixture;

    public SecurityBaselineTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-084")]
    public async Task Session_bootstrap_sets_cookie_path_httponly_and_samesite()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = true });

        using var response = await client.GetAsync("/api/v1/session", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        var list = cookies.ToList();

        var af = Assert.Single(list, c => c.StartsWith("cp_af=", StringComparison.Ordinal));
        Assert.Contains("path=/", af, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", af, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", af, StringComparison.OrdinalIgnoreCase);

        var xsrf = Assert.Single(list, c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        Assert.Contains("path=/", xsrf, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("httponly", xsrf, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", xsrf, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Req", "IMP-084")]
    public async Task Register_without_session_refuses_a_missing_csrf_token()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = true });

        // No session / CSRF cookies yet → CSRF_INVALID (anonymous endpoint, so not AUTH_REQUIRED).
        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new
            {
                displayName = "Ada",
                email = "ada-csrf@example.com",
                password = "password12",
                passwordConfirmation = "password12",
            },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var problem = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("CSRF_INVALID", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    [Trait("Req", "IMP-084")]
    public async Task Anonymous_preferences_accept_csrf()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = true });

        using var session = await client.GetAsync("/api/v1/session", TestContext.Current.CancellationToken);
        session.EnsureSuccessStatusCode();
        var xsrf = ExtractXsrf(session)
            ?? throw new InvalidOperationException("XSRF-TOKEN cookie was not issued.");

        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/preferences");
        request.Headers.Add("X-XSRF-TOKEN", xsrf);
        request.Content = JsonContent.Create(new { language = "hi", theme = "dark" });
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-084")]
    public async Task Auth_failure_problem_details_omit_stack_and_sql()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/__session-probe", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("at CivicPulse", body, StringComparison.Ordinal);
        Assert.DoesNotContain("SELECT", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.Ordinal);
        using var problem = JsonDocument.Parse(body);
        Assert.Equal("AUTH_REQUIRED", problem.RootElement.GetProperty("code").GetString());
    }

    private static string? ExtractXsrf(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return null;
        }

        var xsrf = cookies.FirstOrDefault(c => c.StartsWith(CookieNames.XsrfToken + "=", StringComparison.Ordinal));
        if (xsrf is null)
        {
            return null;
        }

        var value = xsrf[(CookieNames.XsrfToken.Length + 1)..];
        var end = value.IndexOf(';', StringComparison.Ordinal);
        return end >= 0 ? value[..end] : value;
    }
}
