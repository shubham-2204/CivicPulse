using System.Net;
using System.Text;
using System.Text.Json;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CivicPulse.IntegrationTests.Security;

/// <summary>
/// The antiforgery check runs after role authorization and before body binding, validation and
/// record lookup, so a request without the token is refused with CSRF_INVALID even when its body
/// is malformed and its record does not exist.
/// </summary>
[Collection("civicpulse-db")]
public sealed class CsrfOrderTests
{
    private const string MissingId = "999999";
    private const string CitizenEmail = "csrf-citizen@example.com";
    private const string OfficerEmail = "csrf-officer@example.com";

    private readonly DatabaseFixture _fixture;

    public CsrfOrderTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    public enum Caller
    {
        Visitor,
        Citizen,
        Officer,
        Administrator,
    }

    public static TheoryData<string, string, Caller> StateChangingEndpoints => new()
    {
        { "POST", "/api/v1/auth/register", Caller.Visitor },
        { "POST", "/api/v1/auth/login", Caller.Visitor },
        { "POST", "/api/v1/auth/logout", Caller.Citizen },
        { "PUT", "/api/v1/preferences", Caller.Visitor },
        { "PUT", "/api/v1/profile", Caller.Citizen },
        { "POST", "/api/v1/complaints", Caller.Citizen },
        { "PUT", $"/api/v1/complaints/{MissingId}", Caller.Citizen },
        { "POST", $"/api/v1/complaints/{MissingId}/assign", Caller.Administrator },
        { "POST", $"/api/v1/complaints/{MissingId}/reject", Caller.Administrator },
        { "POST", $"/api/v1/complaints/{MissingId}/start", Caller.Officer },
        { "POST", $"/api/v1/complaints/{MissingId}/progress", Caller.Officer },
        { "POST", $"/api/v1/complaints/{MissingId}/resolve", Caller.Officer },
        { "POST", $"/api/v1/complaints/{MissingId}/confirm", Caller.Citizen },
        { "POST", $"/api/v1/complaints/{MissingId}/reopen", Caller.Citizen },
        { "POST", $"/api/v1/complaints/{MissingId}/delete", Caller.Citizen },
        { "POST", $"/api/v1/complaints/{MissingId}/restore", Caller.Citizen },
        { "POST", $"/api/v1/community/issues/{MissingId}/support", Caller.Citizen },
        { "POST", "/api/v1/admin/officers", Caller.Administrator },
        { "POST", $"/api/v1/admin/officers/{MissingId}/enable", Caller.Administrator },
        { "POST", $"/api/v1/admin/officers/{MissingId}/disable", Caller.Administrator },
    };

    [Theory]
    [MemberData(nameof(StateChangingEndpoints))]
    public async Task Request_without_antiforgery_token_is_refused_before_body_and_record_checks(
        string method,
        string path,
        Caller caller)
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = await CreateClientAsync(factory, caller);
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent("{", Encoding.UTF8, "application/json"),
        };
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await AssertCsrfRefusalAsync(response);
    }

    [Fact]
    public async Task Sign_out_without_antiforgery_token_keeps_the_session()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = await CreateClientAsync(factory, Caller.Citizen);
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        using var signOut = await client.PostAsync(
            "/api/v1/auth/logout", content: null, TestContext.Current.CancellationToken);
        await AssertCsrfRefusalAsync(signOut);

        using var profile = await client.GetAsync("/api/v1/profile", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
    }

    private static async Task<HttpClient> CreateClientAsync(WebApplicationFactory<Program> factory, Caller caller)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        switch (caller)
        {
            case Caller.Visitor:
                await OfficerTestSupport.RefreshCsrfAsync(client);
                break;
            case Caller.Citizen:
                await OfficerTestSupport.RegisterAndSignInCitizenAsync(client, CitizenEmail);
                break;
            case Caller.Officer:
                await OfficerTestSupport.SeedAdministratorAsync(factory);
                using (var admin = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true }))
                {
                    await OfficerTestSupport.SignInAsync(
                        admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
                    await OfficerTestSupport.CreateOfficerAsync(admin, "Csrf Officer", OfficerEmail);
                }

                await OfficerTestSupport.SignInAsync(client, OfficerEmail, OfficerTestSupport.OfficerPassword);
                break;
            case Caller.Administrator:
                await OfficerTestSupport.SeedAdministratorAsync(factory);
                await OfficerTestSupport.SignInAsync(
                    client, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
                break;
        }

        return client;
    }

    private static async Task AssertCsrfRefusalAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(
            response.StatusCode == HttpStatusCode.Forbidden,
            $"expected 403, got {(int)response.StatusCode} {body}");
        using var problem = JsonDocument.Parse(body);
        Assert.Equal("CSRF_INVALID", problem.RootElement.GetProperty("code").GetString());
    }
}
