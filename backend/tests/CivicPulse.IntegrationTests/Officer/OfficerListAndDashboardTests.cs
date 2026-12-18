using System.Globalization;
using System.Net;
using System.Text.Json;
using CivicPulse.IntegrationTests.Persistence;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Officer;

[Collection("civicpulse-db")]
public sealed class OfficerListAndDashboardTests
{
    private readonly DatabaseFixture _fixture;

    public OfficerListAndDashboardTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-143")]
    [Trait("Req", "API-21")]
    public async Task Assigned_list_is_scoped_filtered_and_paged()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var officerA = factory.CreateClient(new() { HandleCookies = true });
        using var officerB = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerAId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "List Officer A", "list-a@example.com");
        var officerBId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "List Officer B", "list-b@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "list-citizen@example.com");

        long reporterId;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            reporterId = await SqlTestData.InsertCitizenAsync(
                connection, "list-sql-citizen@example.com", TestContext.Current.CancellationToken);

            for (var i = 0; i < 11; i++)
            {
                _ = await SqlTestData.InsertComplaintAsync(
                    connection,
                    reporterId,
                    "CP-LIST-A-" + i.ToString("00", CultureInfo.InvariantCulture),
                    status: i == 0 ? "IN_PROGRESS" : "ASSIGNED",
                    officerId: officerAId,
                    cancellationToken: TestContext.Current.CancellationToken);
            }

            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporterId,
                "CP-LIST-B-OTHER",
                status: "ASSIGNED",
                officerId: officerBId,
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporterId,
                "CP-LIST-A-DELETED",
                status: "ASSIGNED",
                officerId: officerAId,
                deleted: true,
                cancellationToken: TestContext.Current.CancellationToken);
        }

        await OfficerTestSupport.SignInAsync(officerA, "list-a@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.SignInAsync(officerB, "list-b@example.com", OfficerTestSupport.OfficerPassword);

        using (var page0 = await officerA.GetAsync(
                   "/api/v1/officer/complaints?page=0",
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, page0.StatusCode);
            using var doc = JsonDocument.Parse(
                await page0.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(10, doc.RootElement.GetProperty("items").GetArrayLength());
            Assert.Equal(11, doc.RootElement.GetProperty("totalItems").GetInt32());
            Assert.DoesNotContain(
                "CP-LIST-B-OTHER",
                doc.RootElement.GetProperty("items").EnumerateArray()
                    .Select(i => i.GetProperty("reference").GetString()));
            Assert.DoesNotContain(
                "CP-LIST-A-DELETED",
                doc.RootElement.GetProperty("items").EnumerateArray()
                    .Select(i => i.GetProperty("reference").GetString()));
        }

        using (var page1 = await officerA.GetAsync(
                   "/api/v1/officer/complaints?page=1",
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, page1.StatusCode);
            using var doc = JsonDocument.Parse(
                await page1.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(1, doc.RootElement.GetProperty("items").GetArrayLength());
        }

        using (var filtered = await officerA.GetAsync(
                   "/api/v1/officer/complaints?status=IN_PROGRESS&q=CP-LIST-A-00",
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);
            using var doc = JsonDocument.Parse(
                await filtered.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(1, doc.RootElement.GetProperty("items").GetArrayLength());
            Assert.Equal(
                "CP-LIST-A-00",
                doc.RootElement.GetProperty("items")[0].GetProperty("reference").GetString());
        }

        using (var other = await officerB.GetAsync(
                   "/api/v1/officer/complaints",
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, other.StatusCode);
            using var doc = JsonDocument.Parse(
                await other.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(1, doc.RootElement.GetProperty("totalItems").GetInt32());
            Assert.Equal(
                "CP-LIST-B-OTHER",
                doc.RootElement.GetProperty("items")[0].GetProperty("reference").GetString());
        }

        using (var citizenList = await citizen.GetAsync(
                   "/api/v1/officer/complaints",
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                citizenList, HttpStatusCode.Forbidden, "ROLE_NOT_ALLOWED");
        }
    }

    [Fact]
    [Trait("Req", "IMP-144")]
    [Trait("Req", "API-40")]
    public async Task Dashboard_counts_known_dataset_and_excludes_other_officers()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var officerA = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerAId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Dash Officer A", "dash-a@example.com");
        var officerBId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Dash Officer B", "dash-b@example.com");

        var now = _fixture.TimeProvider.GetUtcNow().UtcDateTime;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporterId = await SqlTestData.InsertCitizenAsync(
                connection, "dash-sql-citizen@example.com", TestContext.Current.CancellationToken);

            var assigned = await SqlTestData.InsertComplaintAsync(
                connection, reporterId, "CP-DASH-A-ASSIGNED",
                status: "ASSIGNED", officerId: officerAId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetDueAtAsync(connection, assigned, now.AddDays(1), now.AddDays(-3));

            var assignedOverdue = await SqlTestData.InsertComplaintAsync(
                connection, reporterId, "CP-DASH-A-OVERDUE",
                status: "ASSIGNED", officerId: officerAId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetDueAtAsync(connection, assignedOverdue, now.AddHours(-4), now.AddDays(-5));

            var inProgressOverdue = await SqlTestData.InsertComplaintAsync(
                connection, reporterId, "CP-DASH-A-PROGRESS",
                status: "IN_PROGRESS", officerId: officerAId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetDueAtAsync(connection, inProgressOverdue, now.AddHours(-1), now.AddDays(-2));

            var resolved = await SqlTestData.InsertComplaintAsync(
                connection, reporterId, "CP-DASH-A-RESOLVED",
                status: "RESOLVED", officerId: officerAId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetDueAtAsync(connection, resolved, now.AddDays(-1), now.AddDays(-10));

            var closed = await SqlTestData.InsertComplaintAsync(
                connection, reporterId, "CP-DASH-A-CLOSED",
                status: "CLOSED", officerId: officerAId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetClosedTimesAsync(
                connection,
                closed,
                createdAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                closedAt: new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));

            _ = await SqlTestData.InsertComplaintAsync(
                connection, reporterId, "CP-DASH-A-DELETED",
                status: "ASSIGNED", officerId: officerAId, deleted: true,
                cancellationToken: TestContext.Current.CancellationToken);

            var other = await SqlTestData.InsertComplaintAsync(
                connection, reporterId, "CP-DASH-B-ASSIGNED",
                status: "ASSIGNED", officerId: officerBId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetDueAtAsync(connection, other, now.AddHours(-8), now.AddDays(-6));

            var otherClosed = await SqlTestData.InsertComplaintAsync(
                connection, reporterId, "CP-DASH-B-CLOSED",
                status: "CLOSED", officerId: officerBId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetClosedTimesAsync(
                connection,
                otherClosed,
                createdAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                closedAt: new DateTime(2026, 1, 1, 20, 0, 0, DateTimeKind.Utc));
        }

        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "dash-citizen@example.com");
        await OfficerTestSupport.SignInAsync(officerA, "dash-a@example.com", OfficerTestSupport.OfficerPassword);
        using var dashboard = await officerA.GetAsync(
            "/api/v1/officer/dashboard",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
        using var doc = JsonDocument.Parse(
            await dashboard.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var tiles = doc.RootElement.GetProperty("tiles");
        Assert.Equal(2, tiles.GetProperty("newAssignments").GetInt32());
        Assert.Equal(1, tiles.GetProperty("inProgress").GetInt32());
        Assert.Equal(1, tiles.GetProperty("awaitingCitizenCheck").GetInt32());
        Assert.Equal(2, tiles.GetProperty("overdue").GetInt32());
        Assert.Equal(1, tiles.GetProperty("verifiedClosed").GetInt32());
        Assert.Equal(10.0, tiles.GetProperty("averageHoursToClosure").GetDouble());

        var attention = doc.RootElement.GetProperty("needsAttention").EnumerateArray().ToArray();
        Assert.Equal(2, attention.Length);
        Assert.Equal("CP-DASH-A-OVERDUE", attention[0].GetProperty("reference").GetString());
        Assert.Equal("CP-DASH-A-PROGRESS", attention[1].GetProperty("reference").GetString());

        var latest = doc.RootElement.GetProperty("latest").EnumerateArray()
            .Select(i => i.GetProperty("reference").GetString())
            .ToArray();
        Assert.Equal(5, latest.Length);
        Assert.DoesNotContain("CP-DASH-B-ASSIGNED", latest);
        Assert.DoesNotContain("CP-DASH-A-DELETED", latest);

        using var citizenDash = await citizen.GetAsync(
            "/api/v1/officer/dashboard",
            TestContext.Current.CancellationToken);
        await OfficerTestSupport.AssertProblemAsync(
            citizenDash, HttpStatusCode.Forbidden, "ROLE_NOT_ALLOWED");
    }

    private static async Task SetDueAtAsync(
        MySqlConnection connection,
        long complaintId,
        DateTime dueAtUtc,
        DateTime createdAtUtc)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE complaints
            SET created_at = @created,
                due_at = @due
            WHERE id = @id
            """;
        SqlTestData.Add(command, "@created", createdAtUtc);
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
}
