using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Administration;

[Collection("civicpulse-db")]
public sealed class AdministratorWorkflowTests
{
    private const string AdminEmail = "exit-admin@example.com";
    private const string AdminTwoEmail = "exit-admin-two@example.com";
    private const string AdminPassword = "password12";
    private const string OfficerEmail = "exit-officer@example.com";
    private const string CitizenEmail = "exit-citizen@example.com";

    private readonly DatabaseFixture _fixture;

    public AdministratorWorkflowTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-140")]
    public async Task Administrator_endpoints_refuse_visitor_citizen_and_officer()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        await SeedAdministratorsAsync(factory);
        await SignInAsync(admin, AdminEmail);

        long officerId;
        using (var create = await admin.PostAsJsonAsync(
                   "/api/v1/admin/officers",
                   new
                   {
                       displayName = "Matrix Officer",
                       email = OfficerEmail,
                       password = "password12",
                       departmentId = 1,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            using var body = JsonDocument.Parse(
                await create.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            officerId = body.RootElement.GetProperty("id").GetInt64();
        }

        using var visitor = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInCitizenAsync(citizen, CitizenEmail);
        await SignInAsync(officer, OfficerEmail);

        var complaintId = await InsertReportedAsync("CP-EXIT-AUTH");

        foreach (var client in new[] { visitor, citizen, officer })
        {
            await AssertRefusedAsync(client, HttpMethod.Get, "/api/v1/admin/dashboard");
            await AssertRefusedAsync(client, HttpMethod.Get, "/api/v1/admin/complaints");
            await AssertRefusedAsync(client, HttpMethod.Get, "/api/v1/admin/officers");
            await AssertRefusedAsync(
                client,
                HttpMethod.Post,
                "/api/v1/admin/officers",
                new
                {
                    displayName = "Nope",
                    email = "nope@example.com",
                    password = "password12",
                    departmentId = 1,
                });
            await AssertRefusedAsync(client, HttpMethod.Post, $"/api/v1/admin/officers/{officerId}/enable");
            await AssertRefusedAsync(client, HttpMethod.Post, $"/api/v1/admin/officers/{officerId}/disable");
            await AssertRefusedAsync(
                client,
                HttpMethod.Post,
                $"/api/v1/complaints/{complaintId}/assign",
                new { departmentId = 1, officerId, note = "Should be refused xx" });
            await AssertRefusedAsync(
                client,
                HttpMethod.Post,
                $"/api/v1/complaints/{complaintId}/reject",
                new { note = "Should be refused xx" });
        }
    }

    [Fact]
    [Trait("Req", "IMP-140")]
    [Trait("Req", "T-02")]
    [Trait("Req", "T-03")]
    [Trait("Req", "T-04")]
    public async Task Assign_and_reject_cover_failure_scenarios()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        await SeedAdministratorsAsync(factory);
        await SignInAsync(admin, AdminEmail);

        var officerA = await CreateOfficerAsync(admin, "Officer A", "exit-off-a@example.com", 1);
        var officerB = await CreateOfficerAsync(admin, "Officer B", "exit-off-b@example.com", 2);
        var idle = await CreateOfficerAsync(admin, "Idle Officer", "exit-off-idle@example.com", 1);
        var complaintId = await InsertReportedAsync("CP-EXIT-FAIL");

        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/999999/assign",
            new { departmentId = 1, officerId = officerA, note = "Valid reason here" },
            HttpStatusCode.NotFound,
            "REPORT_NOT_FOUND");
        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 99999, officerId = officerA, note = "Valid reason here" },
            HttpStatusCode.BadRequest,
            "DEPARTMENT_INVALID");
        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = 99999, note = "Valid reason here" },
            HttpStatusCode.BadRequest,
            "OFFICER_UNKNOWN");
        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = officerB, note = "Valid reason here" },
            HttpStatusCode.BadRequest,
            "OFFICER_INVALID");
        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = officerA, note = "no" },
            HttpStatusCode.BadRequest,
            "NOTE_REQUIRED_REASON");

        await RefreshCsrfAsync(admin);
        using (var disable = await admin.PostAsync(
                   $"/api/v1/admin/officers/{idle}/disable",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, disable.StatusCode);
        }

        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = idle, note = "Valid reason here" },
            HttpStatusCode.BadRequest,
            "OFFICER_INVALID");

        await RefreshCsrfAsync(admin);
        using (var assign = await admin.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/assign",
                   new { departmentId = 1, officerId = officerA, note = "Valid reason here" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        }

        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/{complaintId}/reject",
            new { note = "Cannot reject assigned" },
            HttpStatusCode.Conflict,
            "REJECT_STATUS_CONFLICT");

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.ExecuteSqlAsync(
                $"UPDATE complaints SET status = 'IN_PROGRESS' WHERE id = {complaintId}",
                TestContext.Current.CancellationToken);
        }

        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = officerA, note = "Valid reason here" },
            HttpStatusCode.Conflict,
            "ASSIGN_STATUS_CONFLICT");

        var rejectId = await InsertReportedAsync("CP-EXIT-REJ");
        await AssertProblemAsync(
            admin,
            $"/api/v1/complaints/{rejectId}/reject",
            new { note = "no" },
            HttpStatusCode.BadRequest,
            "NOTE_REQUIRED_REASON");
        await AssertProblemAsync(
            admin,
            "/api/v1/complaints/999999/reject",
            new { note = "Valid reject reason" },
            HttpStatusCode.NotFound,
            "REPORT_NOT_FOUND");
    }

    [Fact]
    [Trait("Req", "IMP-140")]
    [Trait("Req", "VC-21")]
    public async Task Concurrent_assigns_and_disable_never_leave_disabled_officer_with_work()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var adminOne = factory.CreateClient(new() { HandleCookies = true });
        using var adminTwo = factory.CreateClient(new() { HandleCookies = true });
        await SeedAdministratorsAsync(factory);
        await SignInAsync(adminOne, AdminEmail);
        await SignInAsync(adminTwo, AdminTwoEmail);

        var officerA = await CreateOfficerAsync(adminOne, "Race A", "race-a@example.com", 1);
        var officerB = await CreateOfficerAsync(adminOne, "Race B", "race-b@example.com", 1);
        var complaintId = await InsertReportedAsync("CP-EXIT-RACE");

        await RefreshCsrfAsync(adminOne);
        await RefreshCsrfAsync(adminTwo);
        var first = adminOne.PostAsJsonAsync(
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = officerA, note = "First administrator" },
            TestContext.Current.CancellationToken);
        var second = adminTwo.PostAsJsonAsync(
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = officerB, note = "Second administrator" },
            TestContext.Current.CancellationToken);
        var assignResults = await Task.WhenAll(first, second);
        Assert.All(assignResults, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        foreach (var response in assignResults)
        {
            response.Dispose();
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var complaint = await db.Complaints.SingleAsync(
                c => c.Id == complaintId, TestContext.Current.CancellationToken);
            Assert.Equal(ComplaintStatus.Assigned, complaint.Status);
            Assert.True(complaint.AssignedOfficerId == officerA || complaint.AssignedOfficerId == officerB);
        }

        var disableOfficer = await CreateOfficerAsync(adminOne, "Race Disable", "race-d@example.com", 1);
        var disableComplaint = await InsertReportedAsync("CP-EXIT-DIS");
        await RefreshCsrfAsync(adminOne);
        await RefreshCsrfAsync(adminTwo);
        var assignRace = adminOne.PostAsJsonAsync(
            $"/api/v1/complaints/{disableComplaint}/assign",
            new { departmentId = 1, officerId = disableOfficer, note = "Assign during disable" },
            TestContext.Current.CancellationToken);
        var disableRace = adminTwo.PostAsync(
            $"/api/v1/admin/officers/{disableOfficer}/disable",
            null,
            TestContext.Current.CancellationToken);
        var mixed = await Task.WhenAll(assignRace, disableRace);
        var assignStatus = mixed[0].StatusCode;
        var disableStatus = mixed[1].StatusCode;
        mixed[0].Dispose();
        mixed[1].Dispose();

        Assert.True(
            (assignStatus == HttpStatusCode.OK && disableStatus == HttpStatusCode.Conflict)
            || (assignStatus == HttpStatusCode.BadRequest && disableStatus == HttpStatusCode.OK),
            $"Unexpected race outcome assign={assignStatus} disable={disableStatus}");

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var officer = await db.Users.SingleAsync(
                u => u.Id == disableOfficer, TestContext.Current.CancellationToken);
            var complaint = await db.Complaints.SingleAsync(
                c => c.Id == disableComplaint, TestContext.Current.CancellationToken);
            if (!officer.Enabled)
            {
                Assert.False(
                    complaint.AssignedOfficerId == disableOfficer
                    && complaint.DeletedAt is null
                    && complaint.Status is ComplaintStatus.Assigned
                        or ComplaintStatus.InProgress
                        or ComplaintStatus.Resolved);
            }
        }
    }

    [Fact]
    [Trait("Req", "IMP-140")]
    public async Task Administrator_detail_hides_fingerprint_and_anonymous_identity()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        await SeedAdministratorsAsync(factory);
        await SignInAsync(admin, AdminEmail);

        long complaintId;
        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporterId = await SqlTestData.InsertCitizenAsync(
                connection, "secret-reporter@example.com", TestContext.Current.CancellationToken);
            complaintId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporterId,
                "CP-EXIT-PRIV",
                cancellationToken: TestContext.Current.CancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE complaints SET anonymous = 1 WHERE id = @id";
            SqlTestData.Add(command, "@id", complaintId);
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        using var detail = await admin.GetAsync(
            $"/api/v1/complaints/{complaintId}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var json = await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(SqlTestData.Fingerprint, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret-reporter@example.com", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fingerprint", json, StringComparison.OrdinalIgnoreCase);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("ANONYMOUS", doc.RootElement.GetProperty("reportedBy").GetString());
        Assert.True(doc.RootElement.GetProperty("anonymous").GetBoolean());
        Assert.False(doc.RootElement.TryGetProperty("reporterId", out _));
        Assert.False(doc.RootElement.TryGetProperty("reporterFingerprint", out _));
    }

    private async Task<long> InsertReportedAsync(string reference)
    {
        await using var connection = new MySqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        var reporterId = await SqlTestData.InsertCitizenAsync(
            connection,
            $"{reference.ToLowerInvariant()}@example.com",
            TestContext.Current.CancellationToken);
        return await SqlTestData.InsertComplaintAsync(
            connection,
            reporterId,
            reference,
            cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task AssertRefusedAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        object? body = null)
    {
        await RefreshCsrfAsync(client);
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden,
            $"{method} {url} returned {(int)response.StatusCode}");
    }

    private static async Task AssertProblemAsync(
        HttpClient client,
        string url,
        object body,
        HttpStatusCode status,
        string code)
    {
        await RefreshCsrfAsync(client);
        using var response = await client.PostAsJsonAsync(url, body, TestContext.Current.CancellationToken);
        Assert.Equal(status, response.StatusCode);
        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(code, doc.RootElement.GetProperty("code").GetString());
    }

    private static async Task<long> CreateOfficerAsync(
        HttpClient admin,
        string name,
        string email,
        long departmentId)
    {
        await RefreshCsrfAsync(admin);
        using var create = await admin.PostAsJsonAsync(
            "/api/v1/admin/officers",
            new { displayName = name, email, password = "password12", departmentId },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var body = JsonDocument.Parse(
            await create.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("id").GetInt64();
    }

    private static async Task SeedAdministratorsAsync(CivicPulseApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        db.Users.Add(
            User.CreateAdministrator(
                AdminEmail,
                hasher.Hash(AdminPassword),
                "Exit Admin",
                time.GetUtcNow().UtcDateTime));
        db.Users.Add(
            User.CreateAdministrator(
                AdminTwoEmail,
                hasher.Hash(AdminPassword),
                "Exit Admin Two",
                time.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SignInAsync(HttpClient client, string email)
    {
        await RefreshCsrfAsync(client);
        using var login = await ApiTestHelpers.SignInAsync(
            client, email, AdminPassword, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await RefreshCsrfAsync(client);
    }

    private static async Task RegisterAndSignInCitizenAsync(HttpClient client, string email)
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

        await SignInAsync(client, email);
    }

    private static async Task RefreshCsrfAsync(HttpClient client)
    {
        var token = await ApiTestHelpers.ReadCsrfTokenAsync(client, TestContext.Current.CancellationToken);
        if (string.IsNullOrWhiteSpace(token))
        {
            using var session = await client.GetAsync("/api/v1/session", TestContext.Current.CancellationToken);
            token = await ApiTestHelpers.ReadCsrfTokenAsync(client, TestContext.Current.CancellationToken);
            _ = session;
        }

        if (!string.IsNullOrWhiteSpace(token))
        {
            client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
            client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
        }
    }
}
