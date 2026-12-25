using System.Globalization;
using System.Net;
using System.Text.Json;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Insights;

[Collection("civicpulse-db")]
public sealed class ClosureAveragePrecisionTests
{
    private readonly DatabaseFixture _fixture;

    public ClosureAveragePrecisionTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Closure_averages_keep_sub_second_precision_for_every_role()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var visitor = factory.CreateClient();

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Precision Officer", "precision-officer@example.com");
        await OfficerTestSupport.SignInAsync(
            officer, "precision-officer@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "precision-citizen@example.com");

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var citizenId = await UserIdAsync(connection, "precision-citizen@example.com");
            var shortId = await SqlTestData.InsertComplaintAsync(
                connection,
                citizenId,
                "CP-PREC-SHORT",
                status: "CLOSED",
                officerId: officerId,
                cancellationToken: TestContext.Current.CancellationToken);
            var longId = await SqlTestData.InsertComplaintAsync(
                connection,
                citizenId,
                "CP-PREC-LONG",
                status: "CLOSED",
                officerId: officerId,
                cancellationToken: TestContext.Current.CancellationToken);
            await SetClosedDurationAsync(
                connection,
                shortId,
                "2026-03-01 00:00:00.000000",
                "2026-03-01 00:00:00.600000");
            await SetClosedDurationAsync(
                connection,
                longId,
                "2026-03-01 01:00:00.000000",
                "2026-03-01 01:05:59.600000");
        }

        // 0.6s and 359.6s average to 180.1s = 0.1 hours. Whole-second truncation
        // would average 179.5s and round to 0.0 hours.
        await AssertHoursAsync(citizen, "/api/v1/insights", 0.1);
        await AssertHoursAsync(officer, "/api/v1/insights", 0.1);
        await AssertHoursAsync(admin, "/api/v1/insights", 0.1);
        await AssertHoursAsync(admin, "/api/v1/admin/dashboard", 0.1, tiles: true);
        await AssertHoursAsync(officer, "/api/v1/officer/dashboard", 0.1, tiles: true);
        await AssertHoursAsync(visitor, "/api/v1/public/statistics", 0.1);
    }

    private static async Task AssertHoursAsync(
        HttpClient client,
        string path,
        double expected,
        bool tiles = false)
    {
        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var root = tiles ? doc.RootElement.GetProperty("tiles") : doc.RootElement;
        Assert.Equal(expected, root.GetProperty("averageHoursToClosure").GetDouble());
    }

    private static async Task<long> UserIdAsync(MySqlConnection connection, string email)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id FROM users WHERE email = @email";
        SqlTestData.Add(command, "@email", email);
        var value = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static async Task SetClosedDurationAsync(
        MySqlConnection connection,
        long complaintId,
        string createdAt,
        string closedAt)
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
