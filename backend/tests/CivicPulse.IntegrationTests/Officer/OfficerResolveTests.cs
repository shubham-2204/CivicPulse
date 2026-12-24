using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace CivicPulse.IntegrationTests.Officer;

[Collection("civicpulse-db")]
public sealed class OfficerResolveTests
{
    private readonly DatabaseFixture _fixture;

    public OfficerResolveTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-142")]
    [Trait("Req", "API-29")]
    [Trait("Req", "T-07")]
    public async Task Resolve_stores_repair_evidence_and_event()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        var ready = await PrepareInProgressAsync(factory, "resolve-ok");

        await OfficerTestSupport.RefreshCsrfAsync(ready.Officer);
        using var form = OfficerTestSupport.BuildResolveForm(
            "  Repair finished on site  ", OfficerTestSupport.DrawJpeg(SKColors.ForestGreen));
        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"/api/v1/complaints/{ready.ComplaintId}/resolve")
        {
            Content = form,
        };
        using var response = await ready.Officer.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("RESOLVED", body.RootElement.GetProperty("status").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var complaint = await db.Complaints.SingleAsync(
            c => c.Id == ready.ComplaintId, TestContext.Current.CancellationToken);
        Assert.Equal(ComplaintStatus.Resolved, complaint.Status);
        Assert.NotNull(complaint.ResolvedAt);

        var repair = await db.ComplaintEvidence.AsNoTracking()
            .Where(e => e.ComplaintId == ready.ComplaintId && e.Purpose == EvidencePurpose.Repair)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Single(repair);
        Assert.True(
            await db.EvidenceContents.AsNoTracking()
                .AnyAsync(c => c.EvidenceId == repair[0].Id, TestContext.Current.CancellationToken));

        var submitted = await db.ComplaintEvents.AsNoTracking()
            .SingleAsync(
                e => e.ComplaintId == ready.ComplaintId && e.EventCode == ComplaintEventCode.RepairSubmitted,
                TestContext.Current.CancellationToken);
        Assert.Equal("Repair finished on site", submitted.Note);
    }

    [Fact]
    [Trait("Req", "IMP-142")]
    [Trait("Req", "T-07")]
    [Trait("Req", "EC-41")]
    public async Task Resolve_follows_failure_order_and_allows_one_repair_per_cycle()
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
            admin, "Resolve A", "resolve-a@example.com");
        _ = await OfficerTestSupport.CreateOfficerAsync(admin, "Resolve B", "resolve-b@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "resolve-citizen@example.com");
        await OfficerTestSupport.SignInAsync(officerA, "resolve-a@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.SignInAsync(officerB, "resolve-b@example.com", OfficerTestSupport.OfficerPassword);

        var assignedId = await OfficerTestSupport.SubmitAsync(citizen, "Not started yet");
        await OfficerTestSupport.AssignAsync(admin, assignedId, officerAId);

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var citizenResolve = await PostResolveAsync(
                   citizen, assignedId, OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg()))
        {
            await OfficerTestSupport.AssertProblemAsync(
                citizenResolve, HttpStatusCode.Forbidden, "ROLE_NOT_ALLOWED");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var missing = await PostResolveAsync(
                   officerA, 999999, OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg()))
        {
            await OfficerTestSupport.AssertProblemAsync(
                missing, HttpStatusCode.NotFound, "REPORT_NOT_FOUND");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerB);
        using (var other = await PostResolveAsync(
                   officerB, assignedId, OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg()))
        {
            await OfficerTestSupport.AssertProblemAsync(
                other, HttpStatusCode.Forbidden, "REPORT_NOT_AVAILABLE");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var wrongStatus = await PostResolveAsync(
                   officerA, assignedId, OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg()))
        {
            await OfficerTestSupport.AssertProblemAsync(
                wrongStatus, HttpStatusCode.Conflict, "STATUS_CONFLICT");
        }

        await OfficerTestSupport.StartAsync(officerA, assignedId);

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var shortNote = await PostResolveAsync(
                   officerA, assignedId, "  ab  ", OfficerTestSupport.DrawJpeg()))
        {
            await OfficerTestSupport.AssertProblemAsync(
                shortNote, HttpStatusCode.BadRequest, "NOTE_REQUIRED_UPDATE");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var missingPhoto = await PostResolveAsync(
                   officerA, assignedId, OfficerTestSupport.ValidNote, photo: null))
        {
            await OfficerTestSupport.AssertProblemAsync(
                missingPhoto, HttpStatusCode.BadRequest, "PHOTO_MISSING");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var notImage = await PostResolveAsync(
                   officerA, assignedId, OfficerTestSupport.ValidNote, "not-an-image"u8.ToArray()))
        {
            await OfficerTestSupport.AssertProblemAsync(
                notImage, HttpStatusCode.BadRequest, "PHOTO_NOT_AN_IMAGE");
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var complaint = await db.Complaints.SingleAsync(
                c => c.Id == assignedId, TestContext.Current.CancellationToken);
            Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
            Assert.Null(complaint.ResolvedAt);
            Assert.False(
                await db.ComplaintEvidence.AsNoTracking().AnyAsync(
                    e => e.ComplaintId == assignedId && e.Purpose == EvidencePurpose.Repair,
                    TestContext.Current.CancellationToken));
            Assert.False(
                await db.ComplaintEvents.AsNoTracking().AnyAsync(
                    e => e.ComplaintId == assignedId && e.EventCode == ComplaintEventCode.RepairSubmitted,
                    TestContext.Current.CancellationToken));
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var ok = await PostResolveAsync(
                   officerA, assignedId, OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg()))
        {
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var second = await PostResolveAsync(
                   officerA, assignedId, OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg()))
        {
            await OfficerTestSupport.AssertProblemAsync(
                second, HttpStatusCode.Conflict, "STATUS_CONFLICT");
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            Assert.Equal(
                1,
                await db.ComplaintEvidence.AsNoTracking().CountAsync(
                    e => e.ComplaintId == assignedId && e.Purpose == EvidencePurpose.Repair,
                    TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task Resolve_reports_the_earliest_failure_when_several_inputs_are_wrong()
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
            admin, "Combined A", "combined-a@example.com");
        _ = await OfficerTestSupport.CreateOfficerAsync(admin, "Combined B", "combined-b@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "combined-citizen@example.com");
        await OfficerTestSupport.SignInAsync(officerA, "combined-a@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.SignInAsync(officerB, "combined-b@example.com", OfficerTestSupport.OfficerPassword);

        var assignedId = await OfficerTestSupport.SubmitAsync(citizen, "Combined failure order");
        await OfficerTestSupport.AssignAsync(admin, assignedId, officerAId);
        var notImage = "not-an-image"u8.ToArray();

        await OfficerTestSupport.RefreshCsrfAsync(citizen);
        using (var response = await PostResolveAsync(citizen, 999999, "ab", notImage))
        {
            await OfficerTestSupport.AssertProblemAsync(response, HttpStatusCode.Forbidden, "ROLE_NOT_ALLOWED");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var response = await PostResolveAsync(officerA, 999999, "ab", photo: null))
        {
            await OfficerTestSupport.AssertProblemAsync(response, HttpStatusCode.NotFound, "REPORT_NOT_FOUND");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerB);
        using (var response = await PostResolveAsync(officerB, assignedId, "ab", notImage))
        {
            await OfficerTestSupport.AssertProblemAsync(response, HttpStatusCode.Forbidden, "REPORT_NOT_AVAILABLE");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var response = await PostResolveAsync(officerA, assignedId, "ab", notImage))
        {
            await OfficerTestSupport.AssertProblemAsync(response, HttpStatusCode.Conflict, "STATUS_CONFLICT");
        }

        await OfficerTestSupport.StartAsync(officerA, assignedId);

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var response = await PostResolveAsync(officerA, assignedId, "ab", notImage))
        {
            await OfficerTestSupport.AssertProblemAsync(response, HttpStatusCode.BadRequest, "NOTE_REQUIRED_UPDATE");
        }

        await OfficerTestSupport.RefreshCsrfAsync(officerA);
        using (var response = await PostResolveAsync(officerA, assignedId, note: null, notImage))
        {
            await OfficerTestSupport.AssertProblemAsync(response, HttpStatusCode.BadRequest, "NOTE_REQUIRED_UPDATE");
        }
    }

    [Fact]
    [Trait("Req", "IMP-142")]
    [Trait("Req", "VC-26")]
    public async Task Fault_after_evidence_insert_rolls_back_resolve()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        await using var faultFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<SaveChangesInterceptor, ThrowAfterRepairEvidenceSaveInterceptor>();
            });
        });

        var ready = await PrepareInProgressAsync(faultFactory, "resolve-fault");
        await OfficerTestSupport.RefreshCsrfAsync(ready.Officer);
        using var response = await PostResolveAsync(
            ready.Officer,
            ready.ComplaintId,
            OfficerTestSupport.ValidNote,
            OfficerTestSupport.DrawJpeg());
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        await using var scope = faultFactory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var complaint = await db.Complaints.SingleAsync(
            c => c.Id == ready.ComplaintId, TestContext.Current.CancellationToken);
        Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
        Assert.Null(complaint.ResolvedAt);
        Assert.False(
            await db.ComplaintEvidence.AsNoTracking().AnyAsync(
                e => e.ComplaintId == ready.ComplaintId && e.Purpose == EvidencePurpose.Repair,
                TestContext.Current.CancellationToken));
        Assert.False(
            await db.ComplaintEvents.AsNoTracking().AnyAsync(
                e => e.ComplaintId == ready.ComplaintId && e.EventCode == ComplaintEventCode.RepairSubmitted,
                TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Req", "IMP-142")]
    [Trait("Req", "EC-35")]
    public async Task Delete_racing_resolve_leaves_a_consistent_outcome()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        var ready = await PrepareInProgressAsync(factory, "resolve-race");

        await OfficerTestSupport.RefreshCsrfAsync(ready.Officer);
        await OfficerTestSupport.RefreshCsrfAsync(ready.Citizen);

        using var resolveForm = OfficerTestSupport.BuildResolveForm(
            OfficerTestSupport.ValidNote, OfficerTestSupport.DrawJpeg());
        using var resolveRequest = new HttpRequestMessage(
            HttpMethod.Post, $"/api/v1/complaints/{ready.ComplaintId}/resolve")
        {
            Content = resolveForm,
        };

        var resolveTask = ready.Officer.SendAsync(resolveRequest, TestContext.Current.CancellationToken);
        var deleteTask = ready.Citizen.PostAsync(
            $"/api/v1/complaints/{ready.ComplaintId}/delete",
            null,
            TestContext.Current.CancellationToken);
        await Task.WhenAll(resolveTask, deleteTask);

        using var resolveResponse = await resolveTask;
        using var deleteResponse = await deleteTask;
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var complaint = await db.Complaints.SingleAsync(
            c => c.Id == ready.ComplaintId, TestContext.Current.CancellationToken);
        Assert.NotNull(complaint.DeletedAt);

        var repairCount = await db.ComplaintEvidence.AsNoTracking().CountAsync(
            e => e.ComplaintId == ready.ComplaintId && e.Purpose == EvidencePurpose.Repair,
            TestContext.Current.CancellationToken);
        var repairEvents = await db.ComplaintEvents.AsNoTracking().CountAsync(
            e => e.ComplaintId == ready.ComplaintId && e.EventCode == ComplaintEventCode.RepairSubmitted,
            TestContext.Current.CancellationToken);

        if (resolveResponse.StatusCode == HttpStatusCode.OK)
        {
            Assert.Equal(ComplaintStatus.Resolved, complaint.Status);
            Assert.Equal(1, repairCount);
            Assert.Equal(1, repairEvents);
        }
        else
        {
            await OfficerTestSupport.AssertProblemAsync(
                resolveResponse, HttpStatusCode.NotFound, "REPORT_NOT_FOUND");
            Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
            Assert.Equal(0, repairCount);
            Assert.Equal(0, repairEvents);
        }
    }

    [Fact]
    [Trait("Req", "IMP-142")]
    [Trait("Req", "EC-40")]
    public async Task Reopened_complaint_can_be_resolved_again_with_latest_repair()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        var ready = await PrepareInProgressAsync(factory, "resolve-reopen");

        await OfficerTestSupport.RefreshCsrfAsync(ready.Officer);
        using (var first = await PostResolveAsync(
                   ready.Officer,
                   ready.ComplaintId,
                   "First repair is complete",
                   OfficerTestSupport.DrawJpeg(SKColors.Orange)))
        {
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        }

        await OfficerTestSupport.RefreshCsrfAsync(ready.Citizen);
        using (var reopen = await ready.Citizen.PostAsJsonAsync(
                   $"/api/v1/complaints/{ready.ComplaintId}/reopen",
                   new { note = "The repair did not hold" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reopen.StatusCode);
        }

        await OfficerTestSupport.RefreshCsrfAsync(ready.Officer);
        using (var second = await PostResolveAsync(
                   ready.Officer,
                   ready.ComplaintId,
                   "Second repair is complete",
                   OfficerTestSupport.DrawJpeg(SKColors.Purple)))
        {
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        }

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var repairs = await db.ComplaintEvidence.AsNoTracking()
            .Where(e => e.ComplaintId == ready.ComplaintId && e.Purpose == EvidencePurpose.Repair)
            .OrderBy(e => e.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, repairs.Count);

        using var detail = await ready.Citizen.GetAsync(
            $"/api/v1/complaints/{ready.ComplaintId}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        using var doc = JsonDocument.Parse(
            await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var evidence = doc.RootElement.GetProperty("evidence").EnumerateArray().ToArray();
        var repairItems = evidence
            .Where(e => e.GetProperty("purpose").GetString() == "REPAIR")
            .ToArray();
        Assert.Equal(2, repairItems.Length);
        Assert.Equal(repairs[^1].Id, repairItems[^1].GetProperty("id").GetInt64());
    }

    private static async Task<ReadyComplaint> PrepareInProgressAsync(
        WebApplicationFactory<Program> factory,
        string prefix)
    {
        var admin = factory.CreateClient(new() { HandleCookies = true });
        var citizen = factory.CreateClient(new() { HandleCookies = true });
        var officer = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, prefix + " officer", prefix + "-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, prefix + "-citizen@example.com");
        var complaintId = await OfficerTestSupport.SubmitAsync(citizen, prefix + " report title");
        await OfficerTestSupport.AssignAsync(admin, complaintId, officerId);
        await OfficerTestSupport.SignInAsync(
            officer, prefix + "-officer@example.com", OfficerTestSupport.OfficerPassword);
        await OfficerTestSupport.StartAsync(officer, complaintId);
        return new ReadyComplaint(admin, citizen, officer, complaintId);
    }

    private static async Task<HttpResponseMessage> PostResolveAsync(
        HttpClient client,
        long complaintId,
        string? note,
        byte[]? photo)
    {
        using var form = OfficerTestSupport.BuildResolveForm(note, photo);
        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"/api/v1/complaints/{complaintId}/resolve")
        {
            Content = form,
        };
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private sealed record ReadyComplaint(
        HttpClient Admin,
        HttpClient Citizen,
        HttpClient Officer,
        long ComplaintId);

    private sealed class ThrowAfterRepairEvidenceSaveInterceptor : SaveChangesInterceptor
    {
        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            ThrowIfRepairSaved(eventData.Context);
            return result;
        }

        public override ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            ThrowIfRepairSaved(eventData.Context);
            return ValueTask.FromResult(result);
        }

        private static void ThrowIfRepairSaved(DbContext? context)
        {
            if (context is null)
            {
                return;
            }

            if (context.ChangeTracker.Entries<ComplaintEvidence>()
                .Any(entry => entry.Entity.Purpose == EvidencePurpose.Repair))
            {
                throw new InvalidOperationException("injected after evidence insert");
            }
        }
    }
}
