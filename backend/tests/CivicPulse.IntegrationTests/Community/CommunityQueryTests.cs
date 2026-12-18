using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Community;

[Collection("civicpulse-db")]
public sealed class CommunityQueryTests
{
    private readonly DatabaseFixture _fixture;

    public CommunityQueryTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-151")]
    [Trait("Req", "IMP-152")]
    [Trait("Req", "API-34")]
    [Trait("Req", "API-35")]
    [Trait("Req", "API-36")]
    public async Task Map_feed_and_summary_group_rank_and_hide_identity()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var owner = factory.CreateClient(new() { HandleCookies = true });
        using var other = factory.CreateClient(new() { HandleCookies = true });
        using var visitor = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.RegisterAndSignInCitizenAsync(owner, "community-owner@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(other, "community-other@example.com");

        var ownId = await OfficerTestSupport.SubmitAsync(owner, "Owner community report");
        var otherId = await OfficerTestSupport.SubmitAsync(other, "Other community report");
        var linkedId = await OfficerTestSupport.SubmitAsync(other, "Linked community report");
        await SetIssueRootAsync(linkedId, otherId);

        using (var anonymous = await visitor.GetAsync(
                   "/api/v1/community/map", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        }

        using var map = await owner.GetAsync("/api/v1/community/map", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, map.StatusCode);
        var mapJson = await map.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        AssertNoIdentity(mapJson);
        using var mapDoc = JsonDocument.Parse(mapJson);
        Assert.Equal("CITY", mapDoc.RootElement.GetProperty("area").GetProperty("source").GetString());
        var mapItems = mapDoc.RootElement.GetProperty("items");
        Assert.Equal(2, mapItems.GetArrayLength());
        Assert.Contains(
            mapItems.EnumerateArray(),
            item => item.GetProperty("complaintId").GetInt64() == ownId
                && item.GetProperty("mine").GetBoolean());
        var grouped = mapItems.EnumerateArray()
            .Single(item => item.GetProperty("complaintId").GetInt64() != ownId);
        Assert.Equal(1, grouped.GetProperty("reporterCount").GetInt32());
        Assert.Equal("LOW", grouped.GetProperty("priority").GetString());

        using var feed = await owner.GetAsync("/api/v1/community/feed", TestContext.Current.CancellationToken);
        using var feedDoc = JsonDocument.Parse(
            await feed.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.DoesNotContain(
            feedDoc.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("complaintId").GetInt64() == ownId);

        using var summary = await owner.GetAsync(
            $"/api/v1/community/issues/{otherId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, summary.StatusCode);
        var summaryJson = await summary.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        AssertNoIdentity(summaryJson);
        using var summaryDoc = JsonDocument.Parse(summaryJson);
        Assert.False(summaryDoc.RootElement.GetProperty("canOpenFullReport").GetBoolean());
        Assert.True(summaryDoc.RootElement.GetProperty("canSupport").GetBoolean());
        var timeline = summaryDoc.RootElement.GetProperty("publicTimeline");
        Assert.True(timeline.GetArrayLength() >= 1);
        foreach (var item in timeline.EnumerateArray())
        {
            Assert.True(item.TryGetProperty("eventCode", out _));
            Assert.True(item.TryGetProperty("status", out _));
            Assert.True(item.TryGetProperty("at", out _));
            Assert.False(item.TryGetProperty("note", out _));
            Assert.False(item.TryGetProperty("actorName", out _));
        }
    }

    [Fact]
    [Trait("Req", "IMP-152")]
    [Trait("Req", "EC-54")]
    public async Task Area_resolution_and_invalid_area()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "area-citizen@example.com");
        _ = await OfficerTestSupport.SubmitAsync(citizen, "Area community report");

        using (var half = await citizen.GetAsync(
                   "/api/v1/community/map?lat=26.91", TestContext.Current.CancellationToken))
        {
            await AssertAreaInvalidAsync(half);
        }

        using (var badRadius = await citizen.GetAsync(
                   "/api/v1/community/feed?radiusKm=99", TestContext.Current.CancellationToken))
        {
            await AssertAreaInvalidAsync(badRadius);
        }

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var profile = await citizen.PutAsJsonAsync(
                   "/api/v1/profile",
                   new
                   {
                       displayName = "Citizen",
                       language = "en",
                       theme = "system",
                       homeLatitude = 26.9124,
                       homeLongitude = 75.7873,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        }

        using (var home = await citizen.GetAsync(
                   "/api/v1/community/map", TestContext.Current.CancellationToken))
        {
            using var doc = JsonDocument.Parse(
                await home.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("HOME", doc.RootElement.GetProperty("area").GetProperty("source").GetString());
        }

        using var request = await citizen.GetAsync(
            "/api/v1/community/map?lat=26.85&lon=75.80&radiusKm=12",
            TestContext.Current.CancellationToken);
        using var requestDoc = JsonDocument.Parse(
            await request.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("REQUEST", requestDoc.RootElement.GetProperty("area").GetProperty("source").GetString());
        Assert.Equal(12, requestDoc.RootElement.GetProperty("area").GetProperty("radiusKm").GetInt32());
    }

    [Fact]
    [Trait("Req", "IMP-151")]
    [Trait("Req", "BR-PRI-01")]
    [Trait("Req", "BR-PRI-02")]
    public async Task Distinct_fingerprints_drive_priority_and_window_limits()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "priority-viewer@example.com");

        long firstId;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporter = await SqlTestData.InsertCitizenAsync(
                connection, "priority-seed@example.com", TestContext.Current.CancellationToken);
            firstId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-PRI-ROOT-0001",
                fingerprint: Fingerprint(1),
                cancellationToken: TestContext.Current.CancellationToken);
            for (var i = 2; i <= 5; i++)
            {
                var id = await SqlTestData.InsertComplaintAsync(
                    connection,
                    reporter,
                    $"CP-PRI-ROOT-{i:0000}",
                    fingerprint: Fingerprint(i),
                    cancellationToken: TestContext.Current.CancellationToken);
                await SetIssueRootAsync(connection, id, firstId);
            }
        }

        using var map = await citizen.GetAsync("/api/v1/community/map", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(
            await map.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var card = Assert.Single(doc.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(5, card.GetProperty("reporterCount").GetInt32());
        Assert.Equal("HIGH", card.GetProperty("priority").GetString());
    }

    [Fact]
    [Trait("Req", "IMP-151")]
    [Trait("Req", "EC-46")]
    [Trait("Req", "EC-47")]
    public async Task Window_of_1000_and_cap_of_200_are_enforced()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "window-viewer@example.com");

        long oldestId;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporter = await SqlTestData.InsertCitizenAsync(
                connection, "window-seed@example.com", TestContext.Current.CancellationToken);
            oldestId = await InsertNumberedAsync(connection, reporter, 0);
            await SetCreatedAtAsync(connection, oldestId, DateTime.UtcNow.AddDays(-3));
            for (var i = 1; i <= 1000; i++)
            {
                _ = await InsertNumberedAsync(connection, reporter, i);
            }
        }

        using var map = await citizen.GetAsync("/api/v1/community/map", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(
            await map.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var items = doc.RootElement.GetProperty("items");
        Assert.Equal(200, items.GetArrayLength());
        Assert.DoesNotContain(
            items.EnumerateArray(),
            item => item.GetProperty("complaintId").GetInt64() == oldestId);
    }

    [Fact]
    [Trait("Req", "IMP-152")]
    public async Task Deleted_and_rejected_complaints_are_absent()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "hidden-viewer@example.com");

        long deletedId;
        long rejectedId;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporter = await SqlTestData.InsertCitizenAsync(
                connection, "hidden-seed@example.com", TestContext.Current.CancellationToken);
            deletedId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-HIDDEN-DEL-01",
                deleted: true,
                cancellationToken: TestContext.Current.CancellationToken);
            rejectedId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-HIDDEN-REJ-01",
                status: "REJECTED",
                cancellationToken: TestContext.Current.CancellationToken);
        }

        using var map = await citizen.GetAsync("/api/v1/community/map", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(
            await map.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, doc.RootElement.GetProperty("items").GetArrayLength());

        using var deleted = await citizen.GetAsync(
            $"/api/v1/community/issues/{deletedId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
        using var rejected = await citizen.GetAsync(
            $"/api/v1/community/issues/{rejectedId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, rejected.StatusCode);
    }

    private async Task SetIssueRootAsync(long complaintId, long rootId)
    {
        await using var connection = new MySqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await SetIssueRootAsync(connection, complaintId, rootId);
    }

    private static async Task SetIssueRootAsync(
        MySqlConnection connection,
        long complaintId,
        long rootId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE complaints SET issue_root_id = @root WHERE id = @id";
        SqlTestData.Add(command, "@root", rootId);
        SqlTestData.Add(command, "@id", complaintId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SetCreatedAtAsync(
        MySqlConnection connection,
        long complaintId,
        DateTime createdAtUtc)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE complaints SET created_at = @created WHERE id = @id";
        SqlTestData.Add(command, "@created", createdAtUtc);
        SqlTestData.Add(command, "@id", complaintId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static Task<long> InsertNumberedAsync(
        MySqlConnection connection,
        long reporterId,
        int index) =>
        SqlTestData.InsertComplaintAsync(
            connection,
            reporterId,
            $"CP-WIN-{index:0000}",
            fingerprint: Fingerprint(index + 10),
            cancellationToken: TestContext.Current.CancellationToken);

    private static string Fingerprint(int index) =>
        index.ToString("x", CultureInfo.InvariantCulture).PadLeft(64, '0');

    private static void AssertNoIdentity(string json)
    {
        Assert.DoesNotContain("fingerprint", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("community-owner@example.com", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("community-other@example.com", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("reporterId", json, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task AssertAreaInvalidAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("AREA_INVALID", doc.RootElement.GetProperty("code").GetString());
    }
}
