using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using CivicPulse.IntegrationTests.Officer;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Persistence;

/// <summary>
/// Pins current dashboard, insights, list, map, CSV, similar, and detail output
/// on a mixed seed before query rewrites.
/// </summary>
[Collection("civicpulse-db")]
public sealed class QueryReadEquivalenceTests
{
    private readonly DatabaseFixture _fixture;

    public QueryReadEquivalenceTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Mixed_seed_read_paths_keep_current_results()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var other = factory.CreateClient(new() { HandleCookies = true });
        using var visitor = factory.CreateClient();

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Equiv Officer", "equiv-officer@example.com");
        await OfficerTestSupport.SignInAsync(
            officer, "equiv-officer@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "equiv-citizen@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(other, "equiv-other@example.com");

        long reportedId;
        long assignedId;
        long closedId;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var citizenId = await UserIdAsync(connection, "equiv-citizen@example.com");
            var otherId = await UserIdAsync(connection, "equiv-other@example.com");
            var now = factory.TimeProvider.GetUtcNow().UtcDateTime;

            reportedId = await InsertAsync(
                connection, citizenId, "CP-EQ-REPORTED", "REPORTED", zone: "ZONE_A",
                createdAt: new DateTime(2026, 6, 2, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1));
            assignedId = await InsertAsync(
                connection, citizenId, "CP-EQ-ASSIGNED", "ASSIGNED", officerId, zone: "ZONE_A",
                createdAt: new DateTime(2026, 6, 3, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddHours(-2));
            _ = await InsertAsync(
                connection, citizenId, "CP-EQ-PROGRESS", "IN_PROGRESS", officerId, zone: "ZONE_B",
                createdAt: new DateTime(2026, 6, 4, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1));
            _ = await InsertAsync(
                connection, citizenId, "CP-EQ-RESOLVED", "RESOLVED", officerId, zone: "ZONE_A",
                createdAt: new DateTime(2026, 6, 5, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1));
            closedId = await InsertAsync(
                connection, citizenId, "CP-EQ-CLOSED", "CLOSED", officerId, zone: "ZONE_A",
                createdAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1));
            await SetClosedTimesAsync(
                connection,
                closedId,
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));
            _ = await InsertAsync(
                connection, citizenId, "CP-EQ-REJECTED", "REJECTED", zone: "ZONE_A",
                createdAt: new DateTime(2026, 6, 7, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1));
            _ = await InsertAsync(
                connection, citizenId, "CP-EQ-DELETED", "REPORTED", zone: "ZONE_A",
                createdAt: new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1),
                deleted: true);
            var anonId = await InsertAsync(
                connection, citizenId, "CP-EQ-ANON", "REPORTED", zone: "ZONE_A",
                createdAt: new DateTime(2026, 6, 8, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1));
            await SetAnonymousAsync(connection, anonId);
            _ = await InsertAsync(
                connection, citizenId, "CP-EQ-FAR", "REPORTED", zone: "ZONE_A",
                createdAt: new DateTime(2026, 6, 9, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1),
                latitude: 26.9124,
                longitude: 70.0);
            _ = await InsertAsync(
                connection, otherId, "CP-EQ-OTHER", "REPORTED", zone: "ZONE_B",
                createdAt: new DateTime(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc),
                dueAt: now.AddDays(1));
        }

        using (var dashboard = await admin.GetAsync(
                   "/api/v1/admin/dashboard", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
            using var doc = JsonDocument.Parse(
                await dashboard.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var tiles = doc.RootElement.GetProperty("tiles");
            Assert.Equal(9, tiles.GetProperty("all").GetInt32());
            Assert.Equal(4, tiles.GetProperty("awaitingReview").GetInt32());
            Assert.Equal(2, tiles.GetProperty("assignedOrInProgress").GetInt32());
            Assert.Equal(1, tiles.GetProperty("overdue").GetInt32());
            Assert.Equal(1, tiles.GetProperty("verifiedClosed").GetInt32());
            Assert.Equal(10.0, tiles.GetProperty("averageHoursToClosure").GetDouble());
            Assert.Equal(
                ["CP-EQ-OTHER", "CP-EQ-FAR", "CP-EQ-ANON", "CP-EQ-REPORTED"],
                References(doc.RootElement.GetProperty("awaitingReview")));
            Assert.Equal(["CP-EQ-ASSIGNED"], References(doc.RootElement.GetProperty("overdue")));
            Assert.Equal(1, doc.RootElement.GetProperty("overdueTotal").GetInt32());
            Assert.DoesNotContain(
                "CP-EQ-DELETED",
                References(doc.RootElement.GetProperty("awaitingReview")));
        }

        using (var officerDash = await officer.GetAsync(
                   "/api/v1/officer/dashboard", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, officerDash.StatusCode);
            using var doc = JsonDocument.Parse(
                await officerDash.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var tiles = doc.RootElement.GetProperty("tiles");
            Assert.Equal(1, tiles.GetProperty("newAssignments").GetInt32());
            Assert.Equal(1, tiles.GetProperty("inProgress").GetInt32());
            Assert.Equal(1, tiles.GetProperty("awaitingCitizenCheck").GetInt32());
            Assert.Equal(1, tiles.GetProperty("overdue").GetInt32());
            Assert.Equal(1, tiles.GetProperty("verifiedClosed").GetInt32());
            Assert.Equal(10.0, tiles.GetProperty("averageHoursToClosure").GetDouble());
            Assert.Equal(["CP-EQ-ASSIGNED"], References(doc.RootElement.GetProperty("needsAttention")));
        }

        using (var insights = await admin.GetAsync(
                   "/api/v1/insights", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await insights.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var counts = doc.RootElement.GetProperty("statusCounts");
            Assert.Equal("ALL", doc.RootElement.GetProperty("scope").GetString());
            Assert.Equal(4, counts.GetProperty("REPORTED").GetInt32());
            Assert.Equal(1, counts.GetProperty("ASSIGNED").GetInt32());
            Assert.Equal(1, counts.GetProperty("IN_PROGRESS").GetInt32());
            Assert.Equal(1, counts.GetProperty("RESOLVED").GetInt32());
            Assert.Equal(1, counts.GetProperty("CLOSED").GetInt32());
            Assert.Equal(1, counts.GetProperty("REJECTED").GetInt32());
            Assert.Equal(1, doc.RootElement.GetProperty("overdueCount").GetInt32());
            Assert.Equal(2, doc.RootElement.GetProperty("zonesWithComplaints").GetInt32());
            Assert.Equal(10.0, doc.RootElement.GetProperty("averageHoursToClosure").GetDouble());
            Assert.True(doc.RootElement.TryGetProperty("departmentWorkload", out _));
        }

        using (var citizenInsights = await citizen.GetAsync(
                   "/api/v1/insights", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await citizenInsights.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("OWN", doc.RootElement.GetProperty("scope").GetString());
            Assert.Equal(3, doc.RootElement.GetProperty("statusCounts").GetProperty("REPORTED").GetInt32());
            Assert.Equal(10.0, doc.RootElement.GetProperty("averageHoursToClosure").GetDouble());
            Assert.False(doc.RootElement.TryGetProperty("departmentWorkload", out _));
        }

        using (var officerInsights = await officer.GetAsync(
                   "/api/v1/insights", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await officerInsights.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("ASSIGNED", doc.RootElement.GetProperty("scope").GetString());
            Assert.Equal(1, doc.RootElement.GetProperty("statusCounts").GetProperty("CLOSED").GetInt32());
            Assert.Equal(10.0, doc.RootElement.GetProperty("averageHoursToClosure").GetDouble());
        }

        using (var stats = await visitor.GetAsync(
                   "/api/v1/public/statistics", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await stats.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(8, doc.RootElement.GetProperty("total").GetInt32());
            Assert.Equal(4, doc.RootElement.GetProperty("awaitingReview").GetInt32());
            Assert.Equal(2, doc.RootElement.GetProperty("beingWorkedOn").GetInt32());
            Assert.Equal(2, doc.RootElement.GetProperty("resolved").GetInt32());
            Assert.Equal(25, doc.RootElement.GetProperty("resolvedPercent").GetInt32());
            Assert.Equal(10.0, doc.RootElement.GetProperty("averageHoursToClosure").GetDouble());
        }

        using (var list = await admin.GetAsync(
                   "/api/v1/admin/complaints", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await list.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(9, doc.RootElement.GetProperty("totalItems").GetInt32());
            Assert.Equal(
                [
                    "CP-EQ-OTHER",
                    "CP-EQ-FAR",
                    "CP-EQ-ANON",
                    "CP-EQ-REJECTED",
                    "CP-EQ-RESOLVED",
                    "CP-EQ-PROGRESS",
                    "CP-EQ-ASSIGNED",
                    "CP-EQ-REPORTED",
                    "CP-EQ-CLOSED",
                ],
                References(doc.RootElement.GetProperty("items")));
        }

        using (var mine = await citizen.GetAsync(
                   "/api/v1/me/complaints", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await mine.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(8, doc.RootElement.GetProperty("page").GetProperty("totalItems").GetInt32());
            Assert.DoesNotContain(
                "CP-EQ-OTHER",
                References(doc.RootElement.GetProperty("page").GetProperty("items")));
            Assert.DoesNotContain(
                "CP-EQ-DELETED",
                References(doc.RootElement.GetProperty("page").GetProperty("items")));
        }

        using (var detail = await admin.GetAsync(
                   $"/api/v1/complaints/{reportedId}", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("CP-EQ-REPORTED", doc.RootElement.GetProperty("reference").GetString());
            Assert.Equal("REPORTED", doc.RootElement.GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Array, doc.RootElement.GetProperty("timeline").ValueKind);
        }

        using (var similar = await citizen.GetAsync(
                   "/api/v1/complaints/similar?categoryId=1&lat=26.9124&lon=75.7873",
                   TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await similar.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var ids = doc.RootElement.GetProperty("items").EnumerateArray()
                .Select(i => i.GetProperty("id").GetInt64())
                .ToArray();
            Assert.Contains(assignedId, ids);
            Assert.DoesNotContain(
                await LookupIdAsync("CP-EQ-FAR"),
                ids);
        }

        using (var map = await other.GetAsync(
                   "/api/v1/community/map", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await map.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var refs = doc.RootElement.GetProperty("items").EnumerateArray()
                .Select(i => i.GetProperty("reference").GetString())
                .ToArray();
            Assert.Contains("CP-EQ-ANON", refs);
            Assert.DoesNotContain("CP-EQ-REJECTED", refs);
            Assert.DoesNotContain("CP-EQ-DELETED", refs);
            var anon = doc.RootElement.GetProperty("items").EnumerateArray()
                .Single(i => i.GetProperty("reference").GetString() == "CP-EQ-ANON");
            Assert.False(anon.GetProperty("mine").GetBoolean());
            Assert.DoesNotContain(
                "equiv-citizen@example.com",
                await map.Content.ReadAsStringAsync(TestContext.Current.CancellationToken),
                StringComparison.OrdinalIgnoreCase);
        }

        using (var csv = await admin.GetAsync(
                   "/api/v1/exports/complaints.csv", TestContext.Current.CancellationToken))
        {
            var bytes = await csv.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
            var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            Assert.Contains("CP-EQ-OTHER", text, StringComparison.Ordinal);
            Assert.Contains("CP-EQ-CLOSED", text, StringComparison.Ordinal);
            Assert.DoesNotContain("CP-EQ-DELETED", text, StringComparison.Ordinal);
            Assert.DoesNotContain("equiv-citizen@example.com", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    private async Task<long> LookupIdAsync(string reference)
    {
        await using var connection = new MySqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id FROM complaints WHERE reference = @ref";
        SqlTestData.Add(command, "@ref", reference);
        var value = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static string[] References(JsonElement array) =>
        array.EnumerateArray().Select(i => i.GetProperty("reference").GetString()!).ToArray();

    private static async Task<long> UserIdAsync(MySqlConnection connection, string email)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id FROM users WHERE email = @email";
        SqlTestData.Add(command, "@email", email);
        var value = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static async Task<long> InsertAsync(
        MySqlConnection connection,
        long reporterId,
        string reference,
        string status,
        long? officerId = null,
        string zone = "ZONE_A",
        DateTime? createdAt = null,
        DateTime? dueAt = null,
        bool deleted = false,
        double latitude = 26.9124,
        double longitude = 75.7873)
    {
        var id = await SqlTestData.InsertComplaintAsync(
            connection,
            reporterId,
            reference,
            status: status,
            officerId: officerId,
            latitude: latitude,
            longitude: longitude,
            deleted: deleted,
            zoneCode: zone,
            cancellationToken: TestContext.Current.CancellationToken);
        if (createdAt is DateTime created && dueAt is DateTime due)
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                UPDATE complaints
                SET created_at = @created,
                    updated_at = @created,
                    due_at = @due
                WHERE id = @id
                """;
            SqlTestData.Add(command, "@created", created);
            SqlTestData.Add(command, "@due", due);
            SqlTestData.Add(command, "@id", id);
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        return id;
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

    private static async Task SetAnonymousAsync(MySqlConnection connection, long complaintId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE complaints SET anonymous = 1 WHERE id = @id";
        SqlTestData.Add(command, "@id", complaintId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
