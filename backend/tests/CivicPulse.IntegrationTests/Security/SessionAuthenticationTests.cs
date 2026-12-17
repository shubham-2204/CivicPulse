using System.Globalization;
using System.Net;
using CivicPulse.Api.Security;
using CivicPulse.Application.Security;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Security;

[Collection("civicpulse-db")]
public sealed class SessionAuthenticationTests
{
    private readonly DatabaseFixture _fixture;

    public SessionAuthenticationTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-070")]
    public async Task ValidSessionCookie_Authenticates()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
            });

        var token = await SeedSessionAsync(factory, minutes: 30);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/__session-probe");
        request.Headers.Add("Cookie", $"{CookieNames.Session}={token}");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("authenticated", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Req", "IMP-070")]
    public async Task ExpiredClock_RejectsCookie()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        // Dedicated clock so Advance does not move the shared fixture time for other tests.
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(
            new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
        await using var factory = Infrastructure.CivicPulseApiFactory.ForDatabase(
            _fixture.ConnectionString,
            clock);
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
            });

        var token = await SeedSessionAsync(factory, minutes: 30);
        clock.Advance(TimeSpan.FromMinutes(31));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/__session-probe");
        request.Headers.Add("Cookie", $"{CookieNames.Session}={token}");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-070")]
    public async Task TamperedCookie_Rejects()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
            });

        var token = await SeedSessionAsync(factory, minutes: 30);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/__session-probe");
        request.Headers.Add("Cookie", $"{CookieNames.Session}={token[..^4]}dead");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-070")]
    public async Task RevokedSession_Rejects()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
            });

        var token = await SeedSessionAsync(factory, minutes: 30, revoke: true);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/__session-probe");
        request.Headers.Add("Cookie", $"{CookieNames.Session}={token}");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<string> SeedSessionAsync(
        Infrastructure.CivicPulseApiFactory factory,
        int minutes,
        bool revoke = false)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();
        var userId = await SqlTestData.InsertCitizenAsync(
            connection,
            "session-auth@example.com",
            TestContext.Current.CancellationToken);

        var sessionId = Guid.NewGuid();
        var now = factory.TimeProvider.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(minutes);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                INSERT INTO login_sessions (id, user_id, created_at, expires_at, revoked_at)
                VALUES (@id, @user, @created, @expires, @revoked)
                """;
            SqlTestData.Add(command, "@id", sessionId.ToString("D"));
            SqlTestData.Add(command, "@user", userId);
            SqlTestData.Add(
                command,
                "@created",
                now.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture));
            SqlTestData.Add(
                command,
                "@expires",
                expires.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture));
            if (revoke)
            {
                SqlTestData.Add(
                    command,
                    "@revoked",
                    now.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture));
            }
            else
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = "@revoked";
                parameter.Value = DBNull.Value;
                command.Parameters.Add(parameter);
            }

            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        var tokens = scope.ServiceProvider.GetRequiredService<ISessionTokenService>();
        return tokens.Issue(userId, sessionId, factory.TimeProvider.GetUtcNow().AddMinutes(minutes));
    }
}
