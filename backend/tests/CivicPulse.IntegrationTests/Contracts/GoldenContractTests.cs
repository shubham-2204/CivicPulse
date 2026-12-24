using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace CivicPulse.IntegrationTests.Contracts;

/// <summary>
/// Golden JSON snapshots of the principal responses of TRD 9.15 and the problem-details
/// contract of TRD 8.4 (TRD 27.5, TD-43, IMP-166). The frontend loads the same files as fixtures.
/// </summary>
[Collection("civicpulse-db")]
public sealed class GoldenContractTests
{
    private const string Password = "password12";
    private const string AdminEmail = "golden-admin@example.com";
    private const string OfficerEmail = "golden-officer@example.com";
    private const string CitizenEmail = "golden-citizen@example.com";
    private const string NeighbourEmail = "golden-neighbour@example.com";
    private const string WorkNote = "Crew is on site now";

    private readonly DatabaseFixture _fixture;

    public GoldenContractTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-19")]
    public async Task Me_complaints_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(scenario.Citizen, "/api/v1/me/complaints", "me.complaints.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-22")]
    public async Task Admin_complaints_page_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(scenario.Admin, "/api/v1/admin/complaints", "admin.complaints.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-23")]
    public async Task Closed_complaint_detail_for_administrator_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(
            scenario.Admin,
            $"/api/v1/complaints/{scenario.ClosedId}",
            "complaint.detail.closed.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-34")]
    public async Task Community_map_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(
            scenario.Citizen,
            "/api/v1/community/map?lat=26.9124&lon=75.7873&radiusKm=10",
            "community.map.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-36")]
    public async Task Community_issue_summary_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(
            scenario.Citizen,
            $"/api/v1/community/issues/{scenario.NeighbourAnonymousId}",
            "community.issue.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-38")]
    public async Task Citizen_insights_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(scenario.Citizen, "/api/v1/insights", "insights.citizen.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-38")]
    public async Task Administrator_insights_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(scenario.Admin, "/api/v1/insights", "insights.admin.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-39")]
    public async Task Admin_dashboard_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(scenario.Admin, "/api/v1/admin/dashboard", "admin.dashboard.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-40")]
    public async Task Officer_dashboard_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(scenario.Officer, "/api/v1/officer/dashboard", "officer.dashboard.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-09")]
    public async Task Public_statistics_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(scenario.Visitor, "/api/v1/public/statistics", "public.statistics.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-10")]
    public async Task Public_tracking_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(
            scenario.Visitor,
            $"/api/v1/public/tracking/{scenario.ClosedReference}",
            "public.tracking.get");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-23")]
    public async Task Not_found_problem_matches_golden()
    {
        await using var scenario = await SeedAsync();
        await AssertGoldenAsync(
            scenario.Admin,
            "/api/v1/complaints/999999999",
            "problem.report-not-found",
            HttpStatusCode.NotFound,
            "application/problem+json");
    }

    [Fact]
    [Trait("Req", "TD-43")]
    [Trait("Req", "API-03")]
    public async Task Validation_problem_matches_golden()
    {
        await using var factory = await ResetAndCreateFactoryAsync();
        using var visitor = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RefreshCsrfAsync(visitor);

        using var response = await visitor.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { displayName = "", email = "not-an-email", password = "short", passwordConfirmation = "other" },
            TestContext.Current.CancellationToken);

        await AssertResponseGoldenAsync(
            response,
            "problem.validation",
            HttpStatusCode.BadRequest,
            "application/problem+json");
    }

    [Fact]
    public async Task Session_for_visitor_matches_golden()
    {
        await using var factory = await ResetAndCreateFactoryAsync();
        using var visitor = factory.CreateClient(new() { HandleCookies = true });

        await AssertGoldenAsync(visitor, "/api/v1/session", "session.visitor.get");
    }

    [Fact]
    public async Task Session_for_citizen_matches_golden()
    {
        await using var factory = await ResetAndCreateFactoryAsync();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInAsync(citizen, "Golden Citizen", CitizenEmail);

        await AssertGoldenAsync(citizen, "/api/v1/session", "session.citizen.get");
    }

    private static async Task AssertGoldenAsync(
        HttpClient client,
        string url,
        string snapshot,
        HttpStatusCode expectedStatus = HttpStatusCode.OK,
        string expectedMediaType = "application/json")
    {
        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        await AssertResponseGoldenAsync(response, snapshot, expectedStatus, expectedMediaType);
    }

    private static async Task AssertResponseGoldenAsync(
        HttpResponseMessage response,
        string snapshot,
        HttpStatusCode expectedStatus,
        string expectedMediaType)
    {
        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(expectedStatus == response.StatusCode, $"{snapshot}: HTTP {(int)response.StatusCode} {json}");
        Assert.Equal(expectedMediaType, response.Content.Headers.ContentType?.MediaType);
        AssertNoSecrets(snapshot, json);
        await GoldenJson.AssertMatchesAsync(
            snapshot,
            GoldenNormalizer.Normalize(json),
            TestContext.Current.CancellationToken);
    }

    private static void AssertNoSecrets(string snapshot, string json)
    {
        foreach (var banned in new[]
                 {
                     Password, "passwordHash", "fingerprint", "cp_session", "Golden Neighbour",
                     NeighbourEmail, CitizenEmail, OfficerEmail, AdminEmail,
                 })
        {
            Assert.False(
                json.Contains(banned, StringComparison.OrdinalIgnoreCase),
                $"{snapshot} contains '{banned}'.");
        }
    }

    private async Task<CivicPulseApiFactory> ResetAndCreateFactoryAsync()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        return _fixture.CreateApiFactory();
    }

    private async Task<Scenario> SeedAsync()
    {
        var factory = await ResetAndCreateFactoryAsync();
        await SeedAdministratorAsync(factory);

        var admin = factory.CreateClient(new() { HandleCookies = true });
        var officer = factory.CreateClient(new() { HandleCookies = true });
        var citizen = factory.CreateClient(new() { HandleCookies = true });
        var neighbour = factory.CreateClient(new() { HandleCookies = true });
        var visitor = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SignInAsync(admin, AdminEmail, Password);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(admin, "Golden Officer", OfficerEmail);
        await OfficerTestSupport.SignInAsync(officer, OfficerEmail, Password);
        await RegisterAndSignInAsync(citizen, "Golden Citizen", CitizenEmail);
        await RegisterAndSignInAsync(neighbour, "Golden Neighbour", NeighbourEmail);

        await SubmitAsync(citizen, 1, "Pothole near the market gate", 26.9124, 75.7873);
        var overdueId = await SubmitAsync(citizen, 16, "Broken footpath on the main road", 26.9130, 75.7880);
        var closedId = await SubmitAsync(citizen, 1, "Road cave-in beside the school", 26.9140, 75.7890);
        var neighbourId = await SubmitAsync(
            neighbour, 3, "Garbage pile behind the park", 26.9150, 75.7900, anonymous: true);

        await OfficerTestSupport.AssignAsync(admin, overdueId, officerId);
        await OfficerTestSupport.StartAsync(officer, overdueId);
        await OfficerTestSupport.AssignAsync(admin, closedId, officerId);
        await OfficerTestSupport.StartAsync(officer, closedId);
        await ResolveAsync(officer, closedId);
        await ConfirmAsync(citizen, closedId);

        await PinTimesAsync(overdueId, closedId);

        var closedReference = await ReadReferenceAsync(citizen, closedId);
        return new Scenario(
            factory, admin, officer, citizen, neighbour, visitor, closedId, closedReference, neighbourId);
    }

    /// <summary>
    /// Makes one complaint overdue and gives the closed complaint exactly ten hours to closure,
    /// so overdue flags and averages are deterministic.
    /// </summary>
    private async Task PinTimesAsync(long overdueId, long closedId)
    {
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        await using (var overdue = connection.CreateCommand())
        {
            overdue.CommandText =
                """
                UPDATE complaints
                SET created_at = DATE_SUB(created_at, INTERVAL 30 DAY),
                    due_at = DATE_SUB(due_at, INTERVAL 30 DAY)
                WHERE id = @id
                """;
            SqlTestData.Add(overdue, "@id", overdueId);
            await overdue.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        await using var closed = connection.CreateCommand();
        closed.CommandText =
            """
            UPDATE complaints
            SET created_at = DATE_SUB(closed_at, INTERVAL 10 HOUR)
            WHERE id = @id
            """;
        SqlTestData.Add(closed, "@id", closedId);
        await closed.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SeedAdministratorAsync(CivicPulseApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        db.Users.Add(User.CreateAdministrator(
            AdminEmail, hasher.Hash(Password), "Golden Admin", time.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task RegisterAndSignInAsync(HttpClient client, string displayName, string email)
    {
        await OfficerTestSupport.RefreshCsrfAsync(client);
        using (var register = await client.PostAsJsonAsync(
                   "/api/v1/auth/register",
                   new { displayName, email, password = Password, passwordConfirmation = Password },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        }

        await OfficerTestSupport.SignInAsync(client, email, Password);
    }

    private static async Task<long> SubmitAsync(
        HttpClient client,
        long categoryId,
        string title,
        double latitude,
        double longitude,
        bool anonymous = false)
    {
        await OfficerTestSupport.RefreshCsrfAsync(client);
        using var form = new MultipartFormDataContent
        {
            { new StringContent(categoryId.ToString(CultureInfo.InvariantCulture)), "categoryId" },
            { new StringContent(title), "title" },
            { new StringContent("Reported for the golden contract scenario"), "description" },
            { new StringContent("Near the main gate entrance"), "address" },
            { new StringContent(latitude.ToString(CultureInfo.InvariantCulture)), "latitude" },
            { new StringContent(longitude.ToString(CultureInfo.InvariantCulture)), "longitude" },
            { new StringContent(anonymous ? "true" : "false"), "anonymous" },
        };
        var photo = new ByteArrayContent(OfficerTestSupport.DrawJpeg());
        photo.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(photo, "photo", "photo.jpg");

        using var response = await client.PostAsync("/api/v1/complaints", form, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("id").GetInt64();
    }

    private static async Task ResolveAsync(HttpClient officer, long complaintId)
    {
        await OfficerTestSupport.RefreshCsrfAsync(officer);
        using var form = OfficerTestSupport.BuildResolveForm(WorkNote, OfficerTestSupport.DrawJpeg(SKColors.ForestGreen));
        using var response = await officer.PostAsync(
            $"/api/v1/complaints/{complaintId}/resolve", form, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task ConfirmAsync(HttpClient citizen, long complaintId)
    {
        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using var response = await citizen.PostAsync(
            $"/api/v1/complaints/{complaintId}/confirm", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<string> ReadReferenceAsync(HttpClient client, long complaintId)
    {
        using var response = await client.GetAsync(
            $"/api/v1/complaints/{complaintId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("reference").GetString()!;
    }

    private sealed record Scenario(
        CivicPulseApiFactory Factory,
        HttpClient Admin,
        HttpClient Officer,
        HttpClient Citizen,
        HttpClient Neighbour,
        HttpClient Visitor,
        long ClosedId,
        string ClosedReference,
        long NeighbourAnonymousId) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Admin.Dispose();
            Officer.Dispose();
            Citizen.Dispose();
            Neighbour.Dispose();
            Visitor.Dispose();
            await Factory.DisposeAsync();
        }
    }
}
