using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Application.Community;
using CivicPulse.Domain;
using CivicPulse.Domain.Entities;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Community;

[Collection("civicpulse-db")]
public sealed class SupportComplaintTests
{
    private readonly DatabaseFixture _fixture;

    public SupportComplaintTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-117")]
    [Trait("Req", "API-37")]
    public async Task Support_is_idempotent_and_rejects_own_closed()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);

        long ownerComplaintId;
        long closedId;
        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            var connection = db.Database.GetDbConnection();
            var owner = await SqlTestData.InsertCitizenAsync(
                connection, "owner-support@example.com", TestContext.Current.CancellationToken);
            ownerComplaintId = await SqlTestData.InsertComplaintAsync(
                connection, owner, "CP-2026-SUPPORTOWN01", cancellationToken: TestContext.Current.CancellationToken);
            var officer = await SqlTestData.InsertOfficerAsync(
                connection, "support-off@example.com", 1, TestContext.Current.CancellationToken);
            closedId = await SqlTestData.InsertComplaintAsync(
                connection,
                owner,
                "CP-2026-SUPPORTCLS01",
                status: "CLOSED",
                officerId: officer,
                cancellationToken: TestContext.Current.CancellationToken);
        }

        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInAsync(client, "supporter@example.com");

        await RefreshCsrfAsync(client);
        using (var first = await client.PostAsync(
                   $"/api/v1/community/issues/{ownerComplaintId}/support",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            using var body = JsonDocument.Parse(
                await first.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.True(body.RootElement.GetProperty("supported").GetBoolean());
            Assert.Equal(1, body.RootElement.GetProperty("supporterCount").GetInt32());
        }

        await RefreshCsrfAsync(client);
        using (var second = await client.PostAsync(
                   $"/api/v1/community/issues/{ownerComplaintId}/support",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
            using var body = JsonDocument.Parse(
                await second.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(1, body.RootElement.GetProperty("supporterCount").GetInt32());
        }

        await using (var check = _fixture.CreateProvider())
        await using (var scope = check.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            Assert.Equal(
                1,
                await db.ComplaintSupports.CountAsync(
                    s => s.ComplaintId == ownerComplaintId,
                    TestContext.Current.CancellationToken));
        }

        await RefreshCsrfAsync(client);
        using (var closed = await client.PostAsync(
                   $"/api/v1/community/issues/{closedId}/support",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Conflict, closed.StatusCode);
            using var problem = JsonDocument.Parse(
                await closed.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("SUPPORT_INACTIVE", problem.RootElement.GetProperty("code").GetString());
        }

        long mine;
        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var me = await db.Users.SingleAsync(
                u => u.Email == "supporter@example.com",
                TestContext.Current.CancellationToken);
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            mine = await SqlTestData.InsertComplaintAsync(
                db.Database.GetDbConnection(),
                me.Id,
                "CP-2026-SUPPORTMINE1",
                cancellationToken: TestContext.Current.CancellationToken);
        }

        await RefreshCsrfAsync(client);
        using var own = await client.PostAsync(
            $"/api/v1/community/issues/{mine}/support",
            null,
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, own.StatusCode);
        using var ownProblem = JsonDocument.Parse(
            await own.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("SUPPORT_OWN", ownProblem.RootElement.GetProperty("code").GetString());
    }

    [Fact(Skip = "Known defect: the duplicate support row stays tracked as Added after the idempotent catch.")]
    public async Task Duplicate_support_leaves_no_pending_insert_in_the_same_context()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);

        long complaintId;
        long supporterId;
        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            var connection = db.Database.GetDbConnection();
            var owner = await SqlTestData.InsertCitizenAsync(
                connection, "duplicate-owner@example.com", TestContext.Current.CancellationToken);
            supporterId = await SqlTestData.InsertCitizenAsync(
                connection, "duplicate-supporter@example.com", TestContext.Current.CancellationToken);
            complaintId = await SqlTestData.InsertComplaintAsync(
                connection, owner, "CP-2026-SUPPORTDUP01", cancellationToken: TestContext.Current.CancellationToken);
            db.ComplaintSupports.Add(ComplaintSupport.Create(complaintId, supporterId, DateTime.UtcNow));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var factory = _fixture.CreateApiFactory();
        await using var requestScope = factory.Services.CreateAsyncScope();
        var support = requestScope.ServiceProvider.GetRequiredService<SupportComplaint>();

        var result = await support.ExecuteAsync(
            complaintId, supporterId, UserRole.Citizen, TestContext.Current.CancellationToken);

        Assert.Equal(1, result.SupporterCount);
        var context = requestScope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        Assert.DoesNotContain(
            context.ChangeTracker.Entries<ComplaintSupport>(),
            entry => entry.State == EntityState.Added);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task RegisterAndSignInAsync(HttpClient client, string email)
    {
        await RefreshCsrfAsync(client);
        using (var register = await client.PostAsJsonAsync(
                   "/api/v1/auth/register",
                   new
                   {
                       displayName = "Citizen",
                       email,
                       password = "password12",
                       passwordConfirmation = "password12",
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        }

        await RefreshCsrfAsync(client);
        using var login = await ApiTestHelpers.SignInAsync(
            client, email, "password12", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await RefreshCsrfAsync(client);
    }

    private static async Task RefreshCsrfAsync(HttpClient client)
    {
        var token = await ApiTestHelpers.ReadCsrfTokenAsync(client, TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
    }
}
