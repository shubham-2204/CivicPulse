using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Officer;

[Collection("civicpulse-db")]
public sealed class OfficerStartProgressTests
{
    private readonly DatabaseFixture _fixture;

    public OfficerStartProgressTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-141")]
    [Trait("Req", "API-27")]
    [Trait("Req", "API-28")]
    public async Task Start_then_progress_writes_events_and_leaves_updated_at()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Start Officer", "start-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "start-citizen@example.com");
        var complaintId = await OfficerTestSupport.SubmitAsync(citizen, "Start this assigned report");
        await OfficerTestSupport.AssignAsync(admin, complaintId, officerId);
        await OfficerTestSupport.SignInAsync(officer, "start-officer@example.com", OfficerTestSupport.OfficerPassword);

        await OfficerTestSupport.RefreshCsrfAsync(officer);
        using (var start = await officer.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/start",
                   new { note = "  Crew arrives at dawn  " },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, start.StatusCode);
            using var body = JsonDocument.Parse(
                await start.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("IN_PROGRESS", body.RootElement.GetProperty("status").GetString());
        }

        DateTime updatedAt;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var complaint = await db.Complaints.SingleAsync(
                c => c.Id == complaintId, TestContext.Current.CancellationToken);
            Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
            updatedAt = complaint.UpdatedAt;
            var started = await db.ComplaintEvents.AsNoTracking()
                .SingleAsync(
                    e => e.ComplaintId == complaintId && e.EventCode == ComplaintEventCode.WorkStarted,
                    TestContext.Current.CancellationToken);
            Assert.Equal("Crew arrives at dawn", started.Note);
        }

        await OfficerTestSupport.RefreshCsrfAsync(officer);
        using (var progress = await officer.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/progress",
                   new { note = "Materials delivered today" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, progress.StatusCode);
            using var body = JsonDocument.Parse(
                await progress.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("IN_PROGRESS", body.RootElement.GetProperty("status").GetString());
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var complaint = await db.Complaints.SingleAsync(
                c => c.Id == complaintId, TestContext.Current.CancellationToken);
            Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
            Assert.Equal(updatedAt, complaint.UpdatedAt);
            var progress = await db.ComplaintEvents.AsNoTracking()
                .SingleAsync(
                    e => e.ComplaintId == complaintId && e.EventCode == ComplaintEventCode.ProgressUpdate,
                    TestContext.Current.CancellationToken);
            Assert.Equal("Materials delivered today", progress.Note);
        }
    }

    [Fact]
    [Trait("Req", "IMP-141")]
    [Trait("Req", "T-05")]
    [Trait("Req", "T-06")]
    [Trait("Req", "EC-34")]
    [Trait("Req", "EC-44")]
    public async Task Start_and_progress_follow_failure_order()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officerA = factory.CreateClient(new() { HandleCookies = true });
        using var officerB = factory.CreateClient(new() { HandleCookies = true });
        using var visitor = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerAId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Officer A", "officer-a-t05@example.com");
        var officerBId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Officer B", "officer-b-t05@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "t05-citizen@example.com");
        var complaintId = await OfficerTestSupport.SubmitAsync(citizen, "Failure order report");
        await OfficerTestSupport.AssignAsync(admin, complaintId, officerAId);
        await OfficerTestSupport.SignInAsync(officerA, "officer-a-t05@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.SignInAsync(officerB, "officer-b-t05@example.com", OfficerTestSupport.OfficerPassword);

        await OfficerTestSupport.RefreshCsrfAsync(visitor);
        using (var unauth = await visitor.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                unauth, HttpStatusCode.Unauthorized, "AUTH_REQUIRED");
        }

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var citizenStart = await citizen.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                citizenStart, HttpStatusCode.Forbidden, "ROLE_NOT_ALLOWED");
        }

        await OfficerTestSupport.RefreshCsrfAsync(admin);
        using (var adminStart = await admin.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                adminStart, HttpStatusCode.Forbidden, "ROLE_NOT_ALLOWED");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var missing = await officerA.PostAsJsonAsync(
                   "/api/v1/complaints/999999/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                missing, HttpStatusCode.NotFound, "REPORT_NOT_FOUND");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerB);
        using (var other = await officerB.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                other, HttpStatusCode.Forbidden, "REPORT_NOT_AVAILABLE");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var shortNote = await officerA.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/start",
                   new { note = "   ab  " },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                shortNote, HttpStatusCode.BadRequest, "NOTE_REQUIRED_UPDATE");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var progressTooSoon = await officerA.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/progress",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                progressTooSoon, HttpStatusCode.Conflict, "STATUS_CONFLICT");
        }

        await OfficerTestSupport.StartAsync(officerA, complaintId);

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var startAgain = await officerA.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                startAgain, HttpStatusCode.Conflict, "STATUS_CONFLICT");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var progressShort = await officerA.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/progress",
                   new { note = "  ab  " },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                progressShort, HttpStatusCode.BadRequest, "NOTE_REQUIRED_UPDATE");
        }

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var del = await citizen.PostAsync(
                   $"/api/v1/complaints/{complaintId}/delete",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var deletedStart = await officerA.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                deletedStart, HttpStatusCode.NotFound, "REPORT_NOT_FOUND");
        }

        var reassignedId = await OfficerTestSupport.SubmitAsync(citizen, "Reassigned before start");
        await OfficerTestSupport.AssignAsync(admin, reassignedId, officerAId);
        await OfficerTestSupport.AssignAsync(admin, reassignedId, officerBId);
        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var afterReassign = await officerA.PostAsJsonAsync(
                   $"/api/v1/complaints/{reassignedId}/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                afterReassign, HttpStatusCode.Forbidden, "REPORT_NOT_AVAILABLE");
        }
    }
}
