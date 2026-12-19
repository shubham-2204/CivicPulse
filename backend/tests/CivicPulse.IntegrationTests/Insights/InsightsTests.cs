using System.Net;
using System.Text.Json;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Insights;

[Collection("civicpulse-db")]
public sealed class InsightsTests
{
    private readonly DatabaseFixture _fixture;

    public InsightsTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-153")]
    [Trait("Req", "API-38")]
    [Trait("Req", "EC-51")]
    public async Task Insights_are_role_scoped_and_hide_workload_from_non_admins()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var other = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });
        using var visitor = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Insights Officer", "insights-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "insights-citizen@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(other, "insights-other@example.com");
        await OfficerTestSupport.SignInAsync(
            officer, "insights-officer@example.com", OfficerTestSupport.OfficerPassword);

        using (var anonymous = await visitor.GetAsync(
                   "/api/v1/insights", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        }

        var ownId = await OfficerTestSupport.SubmitAsync(citizen, "Citizen insights report");
        _ = await OfficerTestSupport.SubmitAsync(other, "Other insights report");
        await OfficerTestSupport.AssignAsync(admin, ownId, officerId);

        using (var emptyCitizen = await citizen.GetAsync(
                   "/api/v1/insights", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await emptyCitizen.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("OWN", doc.RootElement.GetProperty("scope").GetString());
            Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("averageHoursToClosure").ValueKind);
            Assert.False(doc.RootElement.TryGetProperty("departmentWorkload", out _));
            Assert.Equal(1, doc.RootElement.GetProperty("statusCounts").GetProperty("ASSIGNED").GetInt32());
        }

        using (var officerInsights = await officer.GetAsync(
                   "/api/v1/insights", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await officerInsights.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("ASSIGNED", doc.RootElement.GetProperty("scope").GetString());
            Assert.False(doc.RootElement.TryGetProperty("departmentWorkload", out _));
            Assert.Equal(1, doc.RootElement.GetProperty("statusCounts").GetProperty("ASSIGNED").GetInt32());
        }

        using var adminInsights = await admin.GetAsync(
            "/api/v1/insights", TestContext.Current.CancellationToken);
        using var adminDoc = JsonDocument.Parse(
            await adminInsights.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("ALL", adminDoc.RootElement.GetProperty("scope").GetString());
        Assert.True(adminDoc.RootElement.TryGetProperty("departmentWorkload", out var workload));
        Assert.True(workload.GetArrayLength() >= 1);
        Assert.Equal(2, adminDoc.RootElement.GetProperty("statusCounts").GetProperty("ASSIGNED").GetInt32()
            + adminDoc.RootElement.GetProperty("statusCounts").GetProperty("REPORTED").GetInt32());
    }

    [Fact]
    [Trait("Req", "IMP-153")]
    public async Task Closed_complaint_produces_average_hours_and_deleted_is_excluded()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporter = await SqlTestData.InsertCitizenAsync(
                connection, "insights-closed@example.com", TestContext.Current.CancellationToken);
            var officer = await SqlTestData.InsertOfficerAsync(
                connection, "insights-closed-off@example.com", 1, TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-INSIGHT-CLOSED1",
                status: "CLOSED",
                officerId: officer,
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-INSIGHT-DELETED",
                deleted: true,
                cancellationToken: TestContext.Current.CancellationToken);
        }

        using var insights = await admin.GetAsync(
            "/api/v1/insights", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(
            await insights.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, doc.RootElement.GetProperty("statusCounts").GetProperty("CLOSED").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("statusCounts").GetProperty("REPORTED").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, doc.RootElement.GetProperty("averageHoursToClosure").ValueKind);
    }

    [Fact]
    [Trait("Req", "IMP-153")]
    [Trait("Req", "TA-19")]
    public async Task Zones_with_complaints_excludes_other()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporter = await SqlTestData.InsertCitizenAsync(
                connection, "insights-zones@example.com", TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-INSIGHT-ZONEA001",
                zoneCode: "ZONE_A",
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-INSIGHT-OTHER001",
                zoneCode: "OTHER",
                cancellationToken: TestContext.Current.CancellationToken);
        }

        using var insights = await admin.GetAsync(
            "/api/v1/insights", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(
            await insights.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, doc.RootElement.GetProperty("zonesWithComplaints").GetInt32());
        Assert.Equal(2, doc.RootElement.GetProperty("byZone").GetArrayLength());
    }
}
