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
public sealed class OfficerWorkflowTests
{
    private readonly DatabaseFixture _fixture;

    public OfficerWorkflowTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-149")]
    public async Task Officer_endpoints_refuse_visitor_citizen_and_administrator()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var visitor = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        _ = await OfficerTestSupport.CreateOfficerAsync(admin, "Auth Officer", "auth-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "auth-citizen@example.com");
        await OfficerTestSupport.SignInAsync(officer, "auth-officer@example.com", OfficerTestSupport.OfficerPassword);

        foreach (var client in new[] { visitor, citizen, admin })
        {
            await AssertRoleRefusedAsync(client, HttpMethod.Get, "/api/v1/officer/dashboard");
            await AssertRoleRefusedAsync(client, HttpMethod.Get, "/api/v1/officer/complaints");
        }

        var complaintId = await OfficerTestSupport.SubmitAsync(citizen, "Officer cannot use citizen tools");
        await AssertRoleRefusedAsync(officer, HttpMethod.Get, "/api/v1/me/complaints");
        await AssertRoleRefusedAsync(officer, HttpMethod.Get, "/api/v1/admin/dashboard");
        await AssertRoleRefusedAsync(officer, HttpMethod.Get, "/api/v1/admin/complaints");
        await AssertRoleRefusedAsync(
            officer,
            HttpMethod.Post,
            $"/api/v1/complaints/{complaintId}/confirm");
        await AssertRoleRefusedAsync(
            officer,
            HttpMethod.Post,
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = 1, note = "Please handle this report" });
        await AssertRoleRefusedAsync(
            officer,
            HttpMethod.Post,
            $"/api/v1/complaints/{complaintId}/reject",
            new { note = "Outside municipal remit area" });

        await OfficerTestSupport.RefreshCsrfAsync(officer);
        using var submitForm = OfficerTestSupport.BuildSubmitForm("Officer must not submit");
        using var submit = await officer.PostAsync(
            "/api/v1/complaints", submitForm, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, submit.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-149")]
    [Trait("Req", "PERM-22")]
    [Trait("Req", "PERM-28")]
    public async Task Other_officer_unassigned_and_deleted_complaints_are_refused()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officerA = factory.CreateClient(new() { HandleCookies = true });
        using var officerB = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerAId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Assigned Officer", "assigned-officer@example.com");
        _ = await OfficerTestSupport.CreateOfficerAsync(admin, "Other Officer", "other-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "scope-citizen@example.com");
        await OfficerTestSupport.SignInAsync(
            officerA, "assigned-officer@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.SignInAsync(
            officerB, "other-officer@example.com", OfficerTestSupport.OfficerPassword);

        var unassignedId = await OfficerTestSupport.SubmitAsync(citizen, "Still waiting for assignment");
        using (var unassigned = await officerA.GetAsync(
                   $"/api/v1/complaints/{unassignedId}", TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                unassigned, HttpStatusCode.Forbidden, "REPORT_NOT_AVAILABLE");
        }

        var assignedId = await OfficerTestSupport.SubmitAsync(citizen, "Assigned to officer A only");
        await OfficerTestSupport.AssignAsync(admin, assignedId, officerAId);

        using (var otherDetail = await officerB.GetAsync(
                   $"/api/v1/complaints/{assignedId}", TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                otherDetail, HttpStatusCode.Forbidden, "REPORT_NOT_AVAILABLE");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerB);
        using (var otherStart = await officerB.PostAsJsonAsync(
                   $"/api/v1/complaints/{assignedId}/start",
                   new { note = OfficerTestSupport.ValidNote },
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                otherStart, HttpStatusCode.Forbidden, "REPORT_NOT_AVAILABLE");
        }

        using (var list = await officerB.GetAsync(
                   "/api/v1/officer/complaints", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, list.StatusCode);
            using var doc = JsonDocument.Parse(
                await list.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(0, doc.RootElement.GetProperty("totalItems").GetInt32());
        }

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var del = await citizen.PostAsync(
                   $"/api/v1/complaints/{assignedId}/delete",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        }

        using (var deleted = await officerA.GetAsync(
                   $"/api/v1/complaints/{assignedId}", TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                deleted, HttpStatusCode.NotFound, "REPORT_NOT_FOUND");
        }
    }

    [Fact]
    [Trait("Req", "IMP-149")]
    [Trait("Req", "EC-34")]
    public async Task Start_racing_reassign_never_lets_the_previous_officer_keep_the_work()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officerA = factory.CreateClient(new() { HandleCookies = true });
        using var officerB = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerAId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Race Start A", "race-start-a@example.com");
        var officerBId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Race Start B", "race-start-b@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "race-start-citizen@example.com");
        await OfficerTestSupport.SignInAsync(
            officerA, "race-start-a@example.com", OfficerTestSupport.OfficerPassword);
        var complaintId = await OfficerTestSupport.SubmitAsync(citizen, "Start versus reassign race");
        await OfficerTestSupport.AssignAsync(admin, complaintId, officerAId);

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        await OfficerTestSupport.RefreshCsrfAsync(admin);
        var startTask = officerA.PostAsJsonAsync(
            $"/api/v1/complaints/{complaintId}/start",
            new { note = OfficerTestSupport.ValidNote },
            TestContext.Current.CancellationToken);
        var reassignTask = admin.PostAsJsonAsync(
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId = 1, officerId = officerBId, note = "Reassign during start" },
            TestContext.Current.CancellationToken);
        var results = await Task.WhenAll(startTask, reassignTask);
        var startStatus = results[0].StatusCode;
        var reassignStatus = results[1].StatusCode;
        results[0].Dispose();
        results[1].Dispose();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var complaint = await db.Complaints.SingleAsync(
            c => c.Id == complaintId, TestContext.Current.CancellationToken);

        if (startStatus == HttpStatusCode.OK)
        {
            Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
            Assert.Equal(officerAId, complaint.AssignedOfficerId);
            Assert.Equal(HttpStatusCode.Conflict, reassignStatus);
        }
        else
        {
            Assert.Equal(HttpStatusCode.OK, reassignStatus);
            Assert.Equal(ComplaintStatus.Assigned, complaint.Status);
            Assert.Equal(officerBId, complaint.AssignedOfficerId);
            Assert.True(
                startStatus is HttpStatusCode.Forbidden or HttpStatusCode.Conflict,
                $"Unexpected start status {startStatus}");
        }
    }

    [Fact]
    [Trait("Req", "IMP-149")]
    [Trait("Req", "EC-35")]
    public async Task Resolve_racing_owner_delete_leaves_a_consistent_outcome()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Race Resolve", "race-resolve@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "race-resolve-citizen@example.com");
        var complaintId = await OfficerTestSupport.SubmitAsync(citizen, "Resolve versus delete race");
        await OfficerTestSupport.AssignAsync(admin, complaintId, officerId);
        await OfficerTestSupport.SignInAsync(
            officer, "race-resolve@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.StartAsync(officer, complaintId);

        await OfficerTestSupport.RefreshCsrfAsync(officer);
        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using var resolveForm = OfficerTestSupport.BuildResolveForm(
            OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg());
        using var resolveRequest = new HttpRequestMessage(
            HttpMethod.Post, $"/api/v1/complaints/{complaintId}/resolve")
        {
            Content = resolveForm,
        };
        var resolveTask = officer.SendAsync(resolveRequest, TestContext.Current.CancellationToken);
        var deleteTask = citizen.PostAsync(
            $"/api/v1/complaints/{complaintId}/delete",
            null,
            TestContext.Current.CancellationToken);
        await Task.WhenAll(resolveTask, deleteTask);
        using var resolveResponse = await resolveTask;
        using var deleteResponse = await deleteTask;
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var complaint = await db.Complaints.SingleAsync(
            c => c.Id == complaintId, TestContext.Current.CancellationToken);
        Assert.NotNull(complaint.DeletedAt);
        if (resolveResponse.StatusCode != HttpStatusCode.OK)
        {
            await OfficerTestSupport.AssertProblemAsync(
                resolveResponse, HttpStatusCode.NotFound, "REPORT_NOT_FOUND");
            Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
        }
    }

    [Fact]
    [Trait("Req", "IMP-149")]
    [Trait("Req", "BR-ANO-02")]
    [Trait("Req", "BR-ANO-03")]
    public async Task Officer_never_sees_anonymous_reporter_identity_or_fingerprint()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Anon Officer", "anon-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "secret-anon@example.com");
        var complaintId = await OfficerTestSupport.SubmitAsync(
            citizen, "Anonymous assigned report", anonymous: true);
        await OfficerTestSupport.AssignAsync(admin, complaintId, officerId);
        await OfficerTestSupport.SignInAsync(
            officer, "anon-officer@example.com", OfficerTestSupport.OfficerPassword);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var stored = await db.Complaints.SingleAsync(
            c => c.Id == complaintId, TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(stored.ReporterFingerprint));

        using var detail = await officer.GetAsync(
            $"/api/v1/complaints/{complaintId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var json = await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(stored.ReporterFingerprint, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(SqlTestData.Fingerprint, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret-anon@example.com", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fingerprint", json, StringComparison.OrdinalIgnoreCase);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("ANONYMOUS", doc.RootElement.GetProperty("reportedBy").GetString());
        Assert.True(doc.RootElement.GetProperty("anonymous").GetBoolean());
        Assert.False(doc.RootElement.TryGetProperty("reporterId", out _));
        Assert.False(doc.RootElement.TryGetProperty("reporterFingerprint", out _));
        var timeline = doc.RootElement.GetProperty("timeline");
        Assert.Contains(
            timeline.EnumerateArray(),
            item => item.GetProperty("actorName").GetString() == "Anonymous citizen");

        using var list = await officer.GetAsync(
            "/api/v1/officer/complaints", TestContext.Current.CancellationToken);
        var listJson = await list.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(stored.ReporterFingerprint, listJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret-anon@example.com", listJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fingerprint", listJson, StringComparison.OrdinalIgnoreCase);

        using var dashboard = await officer.GetAsync(
            "/api/v1/officer/dashboard", TestContext.Current.CancellationToken);
        var dashJson = await dashboard.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(stored.ReporterFingerprint, dashJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret-anon@example.com", dashJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fingerprint", dashJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Req", "IMP-150")]
    public async Task Full_lifecycle_T01_to_T11_including_reopen_and_reresolve()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Lifecycle Officer", "lifecycle-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "lifecycle-citizen@example.com");
        await OfficerTestSupport.SignInAsync(
            officer, "lifecycle-officer@example.com", OfficerTestSupport.OfficerPassword);

        var complaintId = await OfficerTestSupport.SubmitAsync(citizen, "Lifecycle report title");
        await AssertStatusAsync(factory, complaintId, ComplaintStatus.Reported);

        await OfficerTestSupport.AssignAsync(admin, complaintId, officerId);
        await AssertStatusAsync(factory, complaintId, ComplaintStatus.Assigned);

        await OfficerTestSupport.RefreshCsrfAsync(admin);
        using (var reassign = await admin.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/assign",
                   new { departmentId = 1, officerId, note = "Keep the same officer" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reassign.StatusCode);
        }

        await OfficerTestSupport.StartAsync(officer, complaintId);
        await AssertStatusAsync(factory, complaintId, ComplaintStatus.InProgress);

        await OfficerTestSupport.RefreshCsrfAsync(officer);
        using (var progress = await officer.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/progress",
                   new { note = "Crew is on site now" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, progress.StatusCode);
        }

        await ResolveAsync(officer, complaintId);
        await AssertStatusAsync(factory, complaintId, ComplaintStatus.Resolved);

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var reopen = await citizen.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/reopen",
                   new { note = "The repair is still incomplete" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reopen.StatusCode);
        }

        await AssertStatusAsync(factory, complaintId, ComplaintStatus.InProgress);
        await ResolveAsync(officer, complaintId);
        await AssertStatusAsync(factory, complaintId, ComplaintStatus.Resolved);

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var confirm = await citizen.PostAsync(
                   $"/api/v1/complaints/{complaintId}/confirm",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        }

        await AssertStatusAsync(factory, complaintId, ComplaintStatus.Closed);

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var del = await citizen.PostAsync(
                   $"/api/v1/complaints/{complaintId}/delete",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        }

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var restore = await citizen.PostAsync(
                   $"/api/v1/complaints/{complaintId}/restore",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        }

        await AssertStatusAsync(factory, complaintId, ComplaintStatus.Closed);

        var rejectedId = await OfficerTestSupport.SubmitAsync(citizen, "Reject this reported issue");
        await OfficerTestSupport.RefreshCsrfAsync(admin);
        using (var reject = await admin.PostAsJsonAsync(
                   $"/api/v1/complaints/{rejectedId}/reject",
                   new { note = "Outside municipal remit area" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        }

        await AssertStatusAsync(factory, rejectedId, ComplaintStatus.Rejected);
    }

    [Fact]
    [Trait("Req", "IMP-150")]
    public async Task Status_action_actor_matrix_refuses_every_forbidden_cell()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var owner = factory.CreateClient(new() { HandleCookies = true });
        using var otherCitizen = factory.CreateClient(new() { HandleCookies = true });
        using var assigned = factory.CreateClient(new() { HandleCookies = true });
        using var otherOfficer = factory.CreateClient(new() { HandleCookies = true });
        using var visitor = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var assignedId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Matrix Assigned", "matrix-assigned@example.com");
        _ = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Matrix Other", "matrix-other@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(owner, "matrix-owner@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(otherCitizen, "matrix-other-citizen@example.com");
        await OfficerTestSupport.SignInAsync(
            assigned, "matrix-assigned@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.SignInAsync(
            otherOfficer, "matrix-other@example.com", OfficerTestSupport.OfficerPassword);

        var reportedId = await OfficerTestSupport.SubmitAsync(owner, "Matrix reported complaint");
        await AssertForbiddenActionsAsync(
            reportedId,
            ComplaintStatus.Reported,
            visitor,
            owner,
            otherCitizen,
            assigned,
            otherOfficer,
            admin,
            assignedId);

        await OfficerTestSupport.AssignAsync(admin, reportedId, assignedId);
        await AssertForbiddenActionsAsync(
            reportedId,
            ComplaintStatus.Assigned,
            visitor,
            owner,
            otherCitizen,
            assigned,
            otherOfficer,
            admin,
            assignedId);

        await OfficerTestSupport.StartAsync(assigned, reportedId);
        await AssertForbiddenActionsAsync(
            reportedId,
            ComplaintStatus.InProgress,
            visitor,
            owner,
            otherCitizen,
            assigned,
            otherOfficer,
            admin,
            assignedId);

        await ResolveAsync(assigned, reportedId);
        await AssertForbiddenActionsAsync(
            reportedId,
            ComplaintStatus.Resolved,
            visitor,
            owner,
            otherCitizen,
            assigned,
            otherOfficer,
            admin,
            assignedId);

        await OfficerTestSupport.RefreshCsrfAsync(owner);
        using (var confirm = await owner.PostAsync(
                   $"/api/v1/complaints/{reportedId}/confirm",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        }

        await AssertForbiddenActionsAsync(
            reportedId,
            ComplaintStatus.Closed,
            visitor,
            owner,
            otherCitizen,
            assigned,
            otherOfficer,
            admin,
            assignedId);

        var rejectedId = await OfficerTestSupport.SubmitAsync(owner, "Matrix rejected complaint");
        await OfficerTestSupport.RefreshCsrfAsync(admin);
        using (var reject = await admin.PostAsJsonAsync(
                   $"/api/v1/complaints/{rejectedId}/reject",
                   new { note = "Outside municipal remit area" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        }

        await AssertForbiddenActionsAsync(
            rejectedId,
            ComplaintStatus.Rejected,
            visitor,
            owner,
            otherCitizen,
            assigned,
            otherOfficer,
            admin,
            assignedId);
    }

    private static async Task AssertForbiddenActionsAsync(
        long complaintId,
        ComplaintStatus status,
        HttpClient visitor,
        HttpClient owner,
        HttpClient otherCitizen,
        HttpClient assigned,
        HttpClient otherOfficer,
        HttpClient admin,
        long officerId)
    {
        var officerActors = status is ComplaintStatus.Assigned
            ? new[] { visitor, owner, otherCitizen, otherOfficer, admin }
            : new[] { visitor, owner, otherCitizen, assigned, otherOfficer, admin };
        foreach (var client in officerActors)
        {
            await AssertActionRefusedAsync(client, complaintId, "start", new { note = OfficerTestSupport.ValidNote });
        }

        var progressActors = status is ComplaintStatus.InProgress
            ? new[] { visitor, owner, otherCitizen, otherOfficer, admin }
            : new[] { visitor, owner, otherCitizen, assigned, otherOfficer, admin };
        foreach (var client in progressActors)
        {
            await AssertActionRefusedAsync(
                client, complaintId, "progress", new { note = OfficerTestSupport.ValidNote });
            await AssertResolveRefusedAsync(client, complaintId);
        }

        foreach (var client in new[] { visitor, otherCitizen, assigned, otherOfficer, admin })
        {
            await AssertActionRefusedAsync(client, complaintId, "confirm");
            await AssertActionRefusedAsync(
                client, complaintId, "reopen", new { note = "The repair is still incomplete" });
            await AssertActionRefusedAsync(client, complaintId, "delete");
        }

        if (status is not ComplaintStatus.Resolved)
        {
            await AssertActionRefusedAsync(owner, complaintId, "confirm");
            await AssertActionRefusedAsync(
                owner, complaintId, "reopen", new { note = "The repair is still incomplete" });
        }

        foreach (var client in new[] { visitor, owner, otherCitizen, assigned, otherOfficer })
        {
            await AssertActionRefusedAsync(
                client,
                complaintId,
                "assign",
                new { departmentId = 1, officerId, note = "Please handle this report" });
            await AssertActionRefusedAsync(
                client, complaintId, "reject", new { note = "Outside municipal remit area" });
        }

        if (status is not ComplaintStatus.Reported and not ComplaintStatus.Assigned)
        {
            await AssertActionRefusedAsync(
                admin,
                complaintId,
                "assign",
                new { departmentId = 1, officerId, note = "Please handle this report" });
        }

        if (status is not ComplaintStatus.Reported)
        {
            await AssertActionRefusedAsync(
                admin, complaintId, "reject", new { note = "Outside municipal remit area" });
        }
    }

    private static async Task AssertResolveRefusedAsync(
        HttpClient client,
        long complaintId)
    {
        await OfficerTestSupport.RefreshCsrfAsync(client);
        using var form = OfficerTestSupport.BuildResolveForm(
            OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg());
        using var response = await client.PostAsync(
            $"/api/v1/complaints/{complaintId}/resolve", form, TestContext.Current.CancellationToken);
        Assert.False(
            response.IsSuccessStatusCode,
            $"resolve unexpectedly succeeded with {(int)response.StatusCode}");
    }

    private static async Task AssertActionRefusedAsync(
        HttpClient client,
        long complaintId,
        string action,
        object? body = null)
    {
        await OfficerTestSupport.RefreshCsrfAsync(client);
        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"/api/v1/complaints/{complaintId}/{action}");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.False(
            response.IsSuccessStatusCode,
            $"{action} unexpectedly succeeded with {(int)response.StatusCode}");
    }

    private static async Task AssertRoleRefusedAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        object? body = null)
    {
        await OfficerTestSupport.RefreshCsrfAsync(client);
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

    private static async Task ResolveAsync(HttpClient officer, long complaintId)
    {
        await OfficerTestSupport.RefreshCsrfAsync(officer);
        using var form = OfficerTestSupport.BuildResolveForm(
            OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg(SKColorFromCycle(complaintId)));
        using var response = await officer.PostAsync(
            $"/api/v1/complaints/{complaintId}/resolve", form, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static SkiaSharp.SKColor SKColorFromCycle(long complaintId)
    {
        return complaintId % 2 == 0 ? SkiaSharp.SKColors.SteelBlue : SkiaSharp.SKColors.DarkOliveGreen;
    }

    private static async Task AssertStatusAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory,
        long complaintId,
        ComplaintStatus expected)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var complaint = await db.Complaints.SingleAsync(
            c => c.Id == complaintId, TestContext.Current.CancellationToken);
        Assert.Equal(expected, complaint.Status);
        Assert.Null(complaint.DeletedAt);
    }
}
