using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Persistence;

namespace CivicPulse.IntegrationTests.Api;

[Collection("civicpulse-db")]
public sealed class ProfileEndpointTests
{
    private readonly DatabaseFixture _fixture;

    public ProfileEndpointTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-118")]
    [Trait("Req", "API-11")]
    [Trait("Req", "API-12")]
    public async Task Get_and_put_profile_ignore_email_role_mass_assignment()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });

        await EnsureCsrfAsync(client);
        using (var register = await client.PostAsJsonAsync(
                   "/api/v1/auth/register",
                   new
                   {
                       displayName = "Profile User",
                       email = "profile@example.com",
                       password = "password12",
                       passwordConfirmation = "password12",
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        }

        await EnsureCsrfAsync(client);
        using var login = await ApiTestHelpers.SignInAsync(
            client, "profile@example.com", "password12", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await EnsureCsrfAsync(client);

        using (var get = await client.GetAsync("/api/v1/profile", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, get.StatusCode);
            using var body = JsonDocument.Parse(
                await get.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("profile@example.com", body.RootElement.GetProperty("email").GetString());
            Assert.Equal("CITIZEN", body.RootElement.GetProperty("role").GetString());
            Assert.Equal("Profile User", body.RootElement.GetProperty("displayName").GetString());
        }

        using (var put = await client.PutAsJsonAsync(
                   "/api/v1/profile",
                   new
                   {
                       displayName = "Updated Name",
                       language = "hi",
                       theme = "dark",
                       phone = "+91 98765 43210",
                       email = "hacker@evil.test",
                       role = "ADMINISTRATOR",
                       id = 999,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, put.StatusCode);
            using var body = JsonDocument.Parse(
                await put.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("Updated Name", body.RootElement.GetProperty("displayName").GetString());
            Assert.Equal("profile@example.com", body.RootElement.GetProperty("email").GetString());
            Assert.Equal("CITIZEN", body.RootElement.GetProperty("role").GetString());
            Assert.Equal("hi", body.RootElement.GetProperty("language").GetString());
            Assert.Equal("dark", body.RootElement.GetProperty("theme").GetString());
        }
    }

    private static async Task EnsureCsrfAsync(HttpClient client)
    {
        var token = await ApiTestHelpers.ReadCsrfTokenAsync(client, TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
    }
}
