using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Administration;

[Collection("civicpulse-db")]
public sealed class AdminDashboardTests
{
    private const string AdminEmail = "dash-admin@example.com";
    private const string AdminPassword = "password12";

    private readonly DatabaseFixture _fixture;

    public AdminDashboardTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-134")]
    [Trait("Req", "API-39")]
    public async Task Dashboard_returns_tiles_lists_and_refuses_non_admin()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });

        await SeedAdministratorAsync(factory);

        long reporterId;
        long officerId;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            reporterId = await SqlTestData.InsertCitizenAsync(
                connection, "dash-citizen@example.com", TestContext.Current.CancellationToken);
            officerId = await SqlTestData.InsertOfficerAsync(
                connection, "dash-officer@example.com", 1, TestContext.Current.CancellationToken);

            var reportedId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporterId,
                "CP-DASH-REPORTED",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetDueAtAsync(connection, reportedId, _fixture.TimeProvider.GetUtcNow().UtcDateTime.AddDays(1));

            var assignedId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporterId,
                "CP-DASH-ASSIGNED",
                status: "ASSIGNED",
                officerId: officerId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetDueAtAsync(connection, assignedId, _fixture.TimeProvider.GetUtcNow().UtcDateTime.AddHours(-2));

            var closedId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporterId,
                "CP-DASH-CLOSED",
                status: "CLOSED",
                officerId: officerId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetClosedTimesAsync(
                connection,
                closedId,
                createdAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                closedAt: new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));

            await SqlTestData.InsertComplaintAsync(
                connection,
                reporterId,
                "CP-DASH-DELETED",
                deleted: true,
                cancellationToken: TestContext.Current.CancellationToken);
        }

        await SignInAdminAsync(client);
        using var response = await client.GetAsync(
            "/api/v1/admin/dashboard",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var tiles = doc.RootElement.GetProperty("tiles");
        Assert.Equal(3, tiles.GetProperty("all").GetInt32());
        Assert.Equal(1, tiles.GetProperty("awaitingReview").GetInt32());
        Assert.Equal(1, tiles.GetProperty("assignedOrInProgress").GetInt32());
        Assert.Equal(1, tiles.GetProperty("overdue").GetInt32());
        Assert.Equal(1, tiles.GetProperty("verifiedClosed").GetInt32());
        Assert.Equal(10.0, tiles.GetProperty("averageHoursToClosure").GetDouble());
        Assert.Equal(1, tiles.GetProperty("activeOfficers").GetInt32());
        Assert.Equal(1, doc.RootElement.GetProperty("awaitingReview").GetArrayLength());
        Assert.Equal(1, doc.RootElement.GetProperty("overdue").GetArrayLength());
        Assert.Equal(1, doc.RootElement.GetProperty("overdueTotal").GetInt32());
        Assert.True(doc.RootElement.GetProperty("departmentWorkload").GetArrayLength() >= 9);
        Assert.True(doc.RootElement.GetProperty("byZone").GetArrayLength() >= 1);
        Assert.True(doc.RootElement.GetProperty("topServices").GetArrayLength() >= 1);

        using var citizenClient = factory.CreateClient(new() { HandleCookies = true });
        await RegisterCitizenAsync(citizenClient, "dash-nonadmin@example.com");
        using var refused = await citizenClient.GetAsync(
            "/api/v1/admin/dashboard",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-134")]
    [Trait("Req", "API-39")]
    public async Task Overdue_is_false_at_due_at_and_true_one_second_later()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await SeedAdministratorAsync(factory);

        var dueAt = factory.TimeProvider.GetUtcNow().UtcDateTime;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporterId = await SqlTestData.InsertCitizenAsync(
                connection, "overdue-citizen@example.com", TestContext.Current.CancellationToken);
            var id = await SqlTestData.InsertComplaintAsync(
                connection,
                reporterId,
                "CP-DASH-DUE",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetDueAtAsync(connection, id, dueAt);
        }

        await SignInAdminAsync(client);

        factory.TimeProvider.SetUtcNow(dueAt);
        using (var atDue = await client.GetAsync(
                   "/api/v1/admin/dashboard",
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, atDue.StatusCode);
            using var doc = JsonDocument.Parse(
                await atDue.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(0, doc.RootElement.GetProperty("overdueTotal").GetInt32());
            Assert.Equal(0, doc.RootElement.GetProperty("tiles").GetProperty("overdue").GetInt32());
        }

        factory.TimeProvider.SetUtcNow(dueAt.AddSeconds(1));
        using (var after = await client.GetAsync(
                   "/api/v1/admin/dashboard",
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, after.StatusCode);
            using var doc = JsonDocument.Parse(
                await after.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(1, doc.RootElement.GetProperty("overdueTotal").GetInt32());
            Assert.Equal(1, doc.RootElement.GetProperty("tiles").GetProperty("overdue").GetInt32());
        }
    }

    [Fact]
    [Trait("Req", "IMP-134")]
    [Trait("Req", "KL-16")]
    public async Task Open_work_bound_counts_at_most_5000_oldest()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await SeedAdministratorAsync(factory);

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporterId = await SqlTestData.InsertCitizenAsync(
                connection, "bound-citizen@example.com", TestContext.Current.CancellationToken);
            await InsertOpenOverdueBatchAsync(
                connection, reporterId, 5001, TestContext.Current.CancellationToken);
        }

        await SignInAdminAsync(client);
        using var response = await client.GetAsync(
            "/api/v1/admin/dashboard",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(5001, doc.RootElement.GetProperty("tiles").GetProperty("all").GetInt32());
        Assert.Equal(5000, doc.RootElement.GetProperty("overdueTotal").GetInt32());
        Assert.Equal(5000, doc.RootElement.GetProperty("tiles").GetProperty("overdue").GetInt32());
        Assert.Equal(6, doc.RootElement.GetProperty("overdue").GetArrayLength());
    }

    private static async Task InsertOpenOverdueBatchAsync(
        MySqlConnection connection,
        long reporterId,
        int count,
        CancellationToken cancellationToken)
    {
        await using (var depth = connection.CreateCommand())
        {
            depth.CommandText = "SET SESSION cte_max_recursion_depth = 10000";
            await depth.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO complaints
              (reference, title, description, address, latitude, longitude,
               category_id, department_id, reporter_id, reporter_fingerprint, anonymous,
               status, assigned_officer_id, zone_code, due_at, issue_root_id,
               created_at, updated_at, resolved_at, closed_at, deleted_at)
            WITH RECURSIVE seq AS (
              SELECT 1 AS n
              UNION ALL
              SELECT n + 1 FROM seq WHERE n < @count
            )
            SELECT
              CONCAT('CP-BOUND-', LPAD(n, 5, '0')),
              'Bound title',
              'Description text for bound test',
              'Address',
              26.9,
              75.8,
              1,
              1,
              @reporter,
              @fp,
              0,
              'REPORTED',
              NULL,
              'ZONE_A',
              DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 1 DAY),
              NULL,
              DATE_ADD('2020-01-01 00:00:00', INTERVAL n SECOND),
              DATE_ADD('2020-01-01 00:00:00', INTERVAL n SECOND),
              NULL,
              NULL,
              NULL
            FROM seq;
            """;
        SqlTestData.Add(command, "@count", count);
        SqlTestData.Add(command, "@reporter", reporterId);
        SqlTestData.Add(command, "@fp", SqlTestData.Fingerprint);
        await command.ExecuteNonQueryAsync(cancellationToken);

        await using var root = connection.CreateCommand();
        root.CommandText =
            """
            UPDATE complaints
            SET issue_root_id = id
            WHERE reporter_id = @reporter AND issue_root_id IS NULL
            """;
        SqlTestData.Add(root, "@reporter", reporterId);
        await root.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task SetDueAtAsync(MySqlConnection connection, long complaintId, DateTime dueAtUtc)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE complaints
            SET created_at = DATE_SUB(@due, INTERVAL 1 DAY),
                due_at = @due
            WHERE id = @id
            """;
        SqlTestData.Add(command, "@due", dueAtUtc);
        SqlTestData.Add(command, "@id", complaintId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SetClosedTimesAsync(
        MySqlConnection connection,
        long complaintId,
        DateTime createdAt,
        DateTime closedAt)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE complaints
            SET created_at = @created,
                closed_at = @closed,
                resolved_at = @closed,
                updated_at = @closed
            WHERE id = @id
            """;
        SqlTestData.Add(command, "@created", createdAt);
        SqlTestData.Add(command, "@closed", closedAt);
        SqlTestData.Add(command, "@id", complaintId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SeedAdministratorAsync(CivicPulseApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        db.Users.Add(
            User.CreateAdministrator(
                AdminEmail,
                hasher.Hash(AdminPassword),
                "Dashboard Admin",
                time.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SignInAdminAsync(HttpClient client)
    {
        await RefreshCsrfAsync(client);
        using var login = await ApiTestHelpers.SignInAsync(
            client, AdminEmail, AdminPassword, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await RefreshCsrfAsync(client);
    }

    private static async Task RegisterCitizenAsync(HttpClient client, string email)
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
