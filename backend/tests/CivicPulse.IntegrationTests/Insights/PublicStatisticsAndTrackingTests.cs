using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Insights;

[Collection("civicpulse-db")]
public sealed class PublicStatisticsAndTrackingTests
{
    private readonly DatabaseFixture _fixture;

    public PublicStatisticsAndTrackingTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-154")]
    [Trait("Req", "API-09")]
    [Trait("Req", "BR-PUB-03")]
    public async Task Statistics_are_anonymous_and_exclude_rejected_and_deleted()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var visitor = factory.CreateClient();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var admin = factory.CreateClient(new() { HandleCookies = true });

        using (var empty = await visitor.GetAsync(
                   "/api/v1/public/statistics", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, empty.StatusCode);
            using var emptyDoc = JsonDocument.Parse(
                await empty.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(0, emptyDoc.RootElement.GetProperty("total").GetInt32());
            Assert.Equal(0, emptyDoc.RootElement.GetProperty("resolvedPercent").GetInt32());
            Assert.Equal(JsonValueKind.Null, emptyDoc.RootElement.GetProperty("averageHoursToClosure").ValueKind);
            Assert.Equal(16, emptyDoc.RootElement.GetProperty("categoryCount").GetInt32());
            Assert.Equal(
                await ZoneCountAsync(visitor),
                emptyDoc.RootElement.GetProperty("zoneCount").GetInt32());
        }

        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "stats-citizen@example.com");
        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);

        var reportedId = await OfficerTestSupport.SubmitAsync(citizen, "Reported stats title");
        var assignedId = await OfficerTestSupport.SubmitAsync(citizen, "Assigned stats title");
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Stats Officer", "stats-officer@example.com");
        await OfficerTestSupport.AssignAsync(admin, assignedId, officerId);

        var rejectedId = await OfficerTestSupport.SubmitAsync(citizen, "Rejected stats title");
        await OfficerTestSupport.RefreshCsrfAsync(admin);
        using (var reject = await admin.PostAsJsonAsync(
                   $"/api/v1/complaints/{rejectedId}/reject",
                   new { note = "Not a civic issue here" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        }

        var deletedId = await OfficerTestSupport.SubmitAsync(citizen, "Deleted stats title");
        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var del = await citizen.PostAsync(
                   $"/api/v1/complaints/{deletedId}/delete",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        }

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporter = await SqlTestData.InsertCitizenAsync(
                connection, "stats-closed@example.com", TestContext.Current.CancellationToken);
            var officer = await SqlTestData.InsertOfficerAsync(
                connection, "stats-closed-off@example.com", 1, TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-STATS-CLOSED1",
                status: "CLOSED",
                officerId: officer,
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-STATS-INPROG1",
                status: "IN_PROGRESS",
                officerId: officer,
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-STATS-RESOLVED",
                status: "RESOLVED",
                officerId: officer,
                cancellationToken: TestContext.Current.CancellationToken);
        }

        using var stats = await visitor.GetAsync(
            "/api/v1/public/statistics", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, stats.StatusCode);
        using var doc = JsonDocument.Parse(
            await stats.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var root = doc.RootElement;
        var awaiting = root.GetProperty("awaitingReview").GetInt32();
        var worked = root.GetProperty("beingWorkedOn").GetInt32();
        var resolved = root.GetProperty("resolved").GetInt32();
        Assert.Equal(1, awaiting);
        Assert.Equal(2, worked);
        Assert.Equal(2, resolved);
        Assert.Equal(awaiting + worked + resolved, root.GetProperty("total").GetInt32());
        Assert.Equal(40, root.GetProperty("resolvedPercent").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, root.GetProperty("averageHoursToClosure").ValueKind);
        _ = reportedId;
    }

    [Fact]
    [Trait("Req", "IMP-154")]
    [Trait("Req", "API-10")]
    [Trait("Req", "BR-PUB-01")]
    [Trait("Req", "BR-PUB-02")]
    [Trait("Req", "KL-09")]
    public async Task Tracking_returns_public_fields_and_uniform_not_found()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var visitor = factory.CreateClient();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var admin = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "track-citizen@example.com");
        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Track Officer", "track-officer@example.com");

        var id = await OfficerTestSupport.SubmitAsync(citizen, "Trackable pothole title", anonymous: true);
        var reference = await ReadReferenceAsync(citizen, id);
        await OfficerTestSupport.AssignAsync(admin, id, officerId);

        using var found = await visitor.GetAsync(
            $"/api/v1/public/tracking/{Uri.EscapeDataString("  " + reference.ToLowerInvariant() + "  ")}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        var json = await found.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        AssertNoPrivateFields(json, "track-citizen@example.com", "Track Officer");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal(reference, root.GetProperty("reference").GetString());
        Assert.Equal("Trackable pothole title", root.GetProperty("title").GetString());
        Assert.Equal("Roads", root.GetProperty("category").GetProperty("name").GetString());
        Assert.Equal(
            "Roads and Infrastructure",
            root.GetProperty("department").GetProperty("name").GetString());
        Assert.Equal("ASSIGNED", root.GetProperty("status").GetString());
        Assert.True(root.TryGetProperty("zoneCode", out _));
        Assert.Equal("Near the main gate entrance", root.GetProperty("address").GetString());
        Assert.True(root.TryGetProperty("createdAt", out _));
        Assert.True(root.TryGetProperty("dueAt", out _));
        Assert.True(root.TryGetProperty("overdue", out _));
        Assert.True(root.TryGetProperty("updatedAt", out _));
        Assert.False(root.TryGetProperty("description", out _));
        Assert.False(root.TryGetProperty("photos", out _));
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            "reference", "title", "category", "department", "status", "zoneCode", "address",
            "createdAt", "dueAt", "overdue", "updatedAt", "timeline",
        };
        foreach (var property in root.EnumerateObject())
        {
            Assert.Contains(property.Name, allowed);
        }

        Assert.Single(root.GetProperty("category").EnumerateObject());
        Assert.Single(root.GetProperty("department").EnumerateObject());

        var timeline = root.GetProperty("timeline");
        Assert.True(timeline.GetArrayLength() >= 2);
        foreach (var item in timeline.EnumerateArray())
        {
            Assert.Equal(3, item.EnumerateObject().Count());
            Assert.True(item.TryGetProperty("eventCode", out _));
            Assert.True(item.TryGetProperty("status", out _));
            Assert.True(item.TryGetProperty("at", out _));
            Assert.NotEqual("DELETED", item.GetProperty("eventCode").GetString());
            Assert.NotEqual("RESTORED", item.GetProperty("eventCode").GetString());
        }

        var rejectedId = await OfficerTestSupport.SubmitAsync(citizen, "Rejected track title");
        var rejectedRef = await ReadReferenceAsync(citizen, rejectedId);
        await OfficerTestSupport.RefreshCsrfAsync(admin);
        using (var reject = await admin.PostAsJsonAsync(
                   $"/api/v1/complaints/{rejectedId}/reject",
                   new { note = "Rejected for tracking test" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        }

        using var rejected = await visitor.GetAsync(
            $"/api/v1/public/tracking/{rejectedRef}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        using var rejectedDoc = JsonDocument.Parse(
            await rejected.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("REJECTED", rejectedDoc.RootElement.GetProperty("status").GetString());

        var deletedId = await OfficerTestSupport.SubmitAsync(citizen, "Deleted track title");
        var deletedRef = await ReadReferenceAsync(citizen, deletedId);
        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var del = await citizen.PostAsync(
                   $"/api/v1/complaints/{deletedId}/delete",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        }

        using var unknown = await visitor.GetAsync(
            "/api/v1/public/tracking/CP-UNKNOWN-REF", TestContext.Current.CancellationToken);
        using var deleted = await visitor.GetAsync(
            $"/api/v1/public/tracking/{deletedRef}", TestContext.Current.CancellationToken);
        using var invalid = await visitor.GetAsync(
            "/api/v1/public/tracking/bad_ref", TestContext.Current.CancellationToken);
        await AssertSameTrackingNotFoundAsync(unknown, deleted, invalid);
    }

    private static async Task<int> ZoneCountAsync(HttpClient visitor)
    {
        using var zones = await visitor.GetAsync("/api/v1/zones", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(
            await zones.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return doc.RootElement.GetProperty("zones").GetArrayLength();
    }

    private static async Task<string> ReadReferenceAsync(HttpClient citizen, long id)
    {
        using var detail = await citizen.GetAsync(
            $"/api/v1/complaints/{id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        using var doc = JsonDocument.Parse(
            await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return doc.RootElement.GetProperty("reference").GetString()!;
    }

    private static void AssertNoPrivateFields(string json, string email, string officerName)
    {
        Assert.DoesNotContain(email, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(officerName, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fingerprint", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("reporterId", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Large pothole causing traffic delay here", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Please handle this report", json, StringComparison.Ordinal);
        Assert.DoesNotContain("actorName", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("note", json, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task AssertSameTrackingNotFoundAsync(params HttpResponseMessage[] responses)
    {
        string? expected = null;
        foreach (var response in responses)
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            using var doc = JsonDocument.Parse(body);
            Assert.Equal("TRACKING_NOT_FOUND", doc.RootElement.GetProperty("code").GetString());
            expected ??= body;
            using var first = JsonDocument.Parse(expected);
            Assert.Equal(
                first.RootElement.GetProperty("code").GetString(),
                doc.RootElement.GetProperty("code").GetString());
            Assert.Equal(
                first.RootElement.GetProperty("detail").GetString(),
                doc.RootElement.GetProperty("detail").GetString());
        }
    }
}
