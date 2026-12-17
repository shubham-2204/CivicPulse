using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Api.Security;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Persistence;

namespace CivicPulse.IntegrationTests.Api;

[Collection("civicpulse-db")]
public sealed class AuthEndpointTests
{
    private readonly DatabaseFixture _fixture;

    public AuthEndpointTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-073")]
    [Trait("Req", "API-02")]
    public async Task Session_Anonymous_IssuesCsrf_AndReturnsLimits()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = true });

        using var response = await client.GetAsync("/api/v1/session", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var root = doc.RootElement;
        Assert.False(root.GetProperty("authenticated").GetBoolean());
        Assert.False(root.GetProperty("sessionExpired").GetBoolean());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("user").ValueKind);
        Assert.Equal(10, root.GetProperty("limits").GetProperty("passwordMinLength").GetInt32());
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        Assert.Contains(cookies, c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        Assert.Contains(cookies, c => c.StartsWith("cp_af=", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-074")]
    [Trait("Req", "API-03")]
    public async Task Register_ThenDuplicate_ReturnsEmailAlreadyRegistered()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = true });

        await EnsureCsrfAsync(client);
        var body = new
        {
            displayName = "Ada Lovelace",
            email = "ada@example.com",
            password = "password12",
            passwordConfirmation = "password12",
        };

        using (var first = await PostJsonAsync(client, "/api/v1/auth/register", body))
        {
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        }

        await EnsureCsrfAsync(client);
        using var second = await PostJsonAsync(client, "/api/v1/auth/register", body);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        using var problem = JsonDocument.Parse(
            await second.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("VALIDATION_FAILED", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal(
            "EMAIL_ALREADY_REGISTERED",
            problem.RootElement.GetProperty("errors").GetProperty("email")[0].GetString());
    }

    [Fact]
    [Trait("Req", "IMP-075")]
    [Trait("Req", "API-04")]
    public async Task Login_Success_SetsSession_AndFailuresMatch()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = true });

        await EnsureCsrfAsync(client);
        using (var register = await PostJsonAsync(
                   client,
                   "/api/v1/auth/register",
                   new
                   {
                       displayName = "Citizen One",
                       email = "citizen1@example.com",
                       password = "password12",
                       passwordConfirmation = "password12",
                   }))
        {
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        }

        await EnsureCsrfAsync(client);
        using (var bad = await PostJsonAsync(
                   client,
                   "/api/v1/auth/login",
                   new { email = "nobody@example.com", password = "password12" }))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
            using var problem = JsonDocument.Parse(
                await bad.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("INVALID_CREDENTIALS", problem.RootElement.GetProperty("code").GetString());
        }

        await EnsureCsrfAsync(client);
        using var login = await PostJsonAsync(
            client,
            "/api/v1/auth/login",
            new { email = "Citizen1@example.com", password = "password12" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.True(login.Headers.TryGetValues("Set-Cookie", out var setCookies));
        Assert.Contains(setCookies, c => c.StartsWith($"{CookieNames.Session}=", StringComparison.Ordinal));

        using var session = await client.GetAsync("/api/v1/session", TestContext.Current.CancellationToken);
        using var sessionJson = JsonDocument.Parse(
            await session.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.True(sessionJson.RootElement.GetProperty("authenticated").GetBoolean());
        Assert.Equal(
            "/community",
            sessionJson.RootElement.GetProperty("user").GetProperty("landingPath").GetString());
    }

    [Fact]
    [Trait("Req", "IMP-076")]
    [Trait("Req", "API-05")]
    public async Task Logout_RevokesSession_AndIsIdempotent()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = true });

        await EnsureCsrfAsync(client);
        await PostJsonAsync(
            client,
            "/api/v1/auth/register",
            new
            {
                displayName = "Citizen Two",
                email = "citizen2@example.com",
                password = "password12",
                passwordConfirmation = "password12",
            });
        await EnsureCsrfAsync(client);
        await PostJsonAsync(
            client,
            "/api/v1/auth/login",
            new { email = "citizen2@example.com", password = "password12" });

        await EnsureCsrfAsync(client);
        using (var logout = await PostJsonAsync(client, "/api/v1/auth/logout", new { }))
        {
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        }

        using (var probe = await client.GetAsync("/api/v1/__session-probe", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, probe.StatusCode);
        }

        using var second = await PostJsonAsync(client, "/api/v1/auth/logout", new { });
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-077")]
    [Trait("Req", "API-06")]
    public async Task Preferences_Anonymous_SetsCookies_AndSafePath()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = true });

        await EnsureCsrfAsync(client);
        using var response = await PutJsonAsync(
            client,
            "/api/v1/preferences",
            new { language = "hi", theme = "dark", next = "//evil.example" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("hi", json.RootElement.GetProperty("language").GetString());
        Assert.Equal("dark", json.RootElement.GetProperty("theme").GetString());
        Assert.Equal("/", json.RootElement.GetProperty("returnPath").GetString());
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        Assert.Contains(cookies, c => c.StartsWith("cp_lang=", StringComparison.Ordinal));
        Assert.Contains(cookies, c => c.StartsWith("cp_theme=", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-078")]
    public async Task ProtectedProbe_WithoutSession_ReturnsAuthRequiredProblem()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/__session-probe", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var problem = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("AUTH_REQUIRED", problem.RootElement.GetProperty("code").GetString());
    }

    private static async Task EnsureCsrfAsync(HttpClient client)
    {
        var token = await ApiTestHelpers.ReadCsrfTokenAsync(client, TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
    }

    private static async Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string url, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body),
        };
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<HttpResponseMessage> PutJsonAsync(HttpClient client, string url, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, url)
        {
            Content = JsonContent.Create(body),
        };
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
