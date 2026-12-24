using System.Net;
using System.Net.Http.Headers;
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
using SkiaSharp;

namespace CivicPulse.IntegrationTests.Administration;

[Collection("civicpulse-db")]
public sealed class AdminAssignRejectOfficersTests
{
    private const string AdminEmail = "phase6-admin@example.com";
    private const string AdminPassword = "password12";
    private const string CitizenPassword = "password12";

    private readonly DatabaseFixture _fixture;

    public AdminAssignRejectOfficersTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-130")]
    [Trait("Req", "API-25")]
    public async Task Assign_then_reassign_writes_events_and_updates_department()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });

        await SeedAdministratorAsync(factory);
        await SignInAsync(client, AdminEmail, AdminPassword);

        long officerA;
        long officerB;
        using (var createA = await client.PostAsJsonAsync(
                   "/api/v1/admin/officers",
                   new
                   {
                       displayName = "Officer Alpha",
                       email = "officer-a@example.com",
                       password = "password12",
                       departmentId = 1,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, createA.StatusCode);
            using var body = JsonDocument.Parse(
                await createA.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            officerA = body.RootElement.GetProperty("id").GetInt64();
        }

        using (var createB = await client.PostAsJsonAsync(
                   "/api/v1/admin/officers",
                   new
                   {
                       displayName = "Officer Beta",
                       email = "officer-b@example.com",
                       password = "password12",
                       departmentId = 2,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, createB.StatusCode);
            using var body = JsonDocument.Parse(
                await createB.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            officerB = body.RootElement.GetProperty("id").GetInt64();
        }

        using var citizenClient = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInCitizenAsync(citizenClient, "reporter-assign@example.com");
        var complaintId = await SubmitAsync(citizenClient, "Assign me please now");

        await RefreshCsrfAsync(client);
        using (var assign = await client.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/assign",
                   new { departmentId = 1, officerId = officerA, note = "Please handle this report" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
            using var body = JsonDocument.Parse(
                await assign.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("ASSIGNED", body.RootElement.GetProperty("status").GetString());
        }

        await RefreshCsrfAsync(client);
        using (var reassign = await client.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/assign",
                   new { departmentId = 2, officerId = officerB, note = "Moving to lighting team" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reassign.StatusCode);
            using var body = JsonDocument.Parse(
                await reassign.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("ASSIGNED", body.RootElement.GetProperty("status").GetString());
        }

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var complaint = await db.Complaints.SingleAsync(
            c => c.Id == complaintId, TestContext.Current.CancellationToken);
        Assert.Equal(2, complaint.DepartmentId);
        Assert.Equal(officerB, complaint.AssignedOfficerId);

        var events = await db.ComplaintEvents.AsNoTracking()
            .Where(e => e.ComplaintId == complaintId)
            .OrderBy(e => e.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Contains(events, e => e.EventCode == ComplaintEventCode.Assigned);
        Assert.Contains(events, e => e.EventCode == ComplaintEventCode.Reassigned);
        var assigned = events.Single(e => e.EventCode == ComplaintEventCode.Assigned);
        Assert.Equal("Please handle this report", assigned.Note);
        Assert.Equal("Officer Alpha", assigned.SubjectName);
    }

    [Fact]
    [Trait("Req", "IMP-131")]
    [Trait("Req", "API-26")]
    public async Task Reject_reported_complaint_is_terminal()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });

        await SeedAdministratorAsync(factory);
        await SignInAsync(client, AdminEmail, AdminPassword);

        using var citizenClient = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInCitizenAsync(citizenClient, "reporter-reject@example.com");
        var complaintId = await SubmitAsync(citizenClient, "Reject this report please");

        await RefreshCsrfAsync(client);
        using var reject = await client.PostAsJsonAsync(
            $"/api/v1/complaints/{complaintId}/reject",
            new { note = "Outside municipal remit area" },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        using var body = JsonDocument.Parse(
            await reject.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("REJECTED", body.RootElement.GetProperty("status").GetString());

        await RefreshCsrfAsync(client);
        using var again = await client.PostAsJsonAsync(
            $"/api/v1/complaints/{complaintId}/reject",
            new { note = "Trying again after reject" },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-132")]
    [Trait("Req", "API-22")]
    public async Task Admin_complaints_lists_active_only_with_category_filter()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });

        await SeedAdministratorAsync(factory);

        using var citizenClient = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInCitizenAsync(citizenClient, "reporter-list@example.com");
        var keepId = await SubmitAsync(citizenClient, "Keep this in the queue");
        var deleteId = await SubmitAsync(citizenClient, "Delete from admin queue");

        await RefreshCsrfAsync(citizenClient);
        using (var del = await citizenClient.PostAsync(
                   $"/api/v1/complaints/{deleteId}/delete", null, TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        }

        await SignInAsync(client, AdminEmail, AdminPassword);
        using var list = await client.GetAsync(
            "/api/v1/admin/complaints?categoryId=1&page=0",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        using var doc = JsonDocument.Parse(
            await list.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var items = doc.RootElement.GetProperty("items");
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(keepId, items[0].GetProperty("id").GetInt64());

        using var badCategory = await client.GetAsync(
            "/api/v1/admin/complaints?categoryId=99999",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, badCategory.StatusCode);

        using var citizenList = await citizenClient.GetAsync(
            "/api/v1/admin/complaints",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, citizenList.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-133")]
    [Trait("Req", "API-42")]
    [Trait("Req", "API-43")]
    [Trait("Req", "API-44")]
    [Trait("Req", "API-45")]
    public async Task Officer_create_enable_disable_and_active_work_guard()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });

        await SeedAdministratorAsync(factory);
        await SignInAsync(client, AdminEmail, AdminPassword);

        long officerId;
        using (var create = await client.PostAsJsonAsync(
                   "/api/v1/admin/officers",
                   new
                   {
                       displayName = "Officer Gamma",
                       email = "officer-g@example.com",
                       password = "password12",
                       departmentId = 1,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            using var body = JsonDocument.Parse(
                await create.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            officerId = body.RootElement.GetProperty("id").GetInt64();
            Assert.True(body.RootElement.GetProperty("enabled").GetBoolean());
        }

        using var citizenClient = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInCitizenAsync(citizenClient, "reporter-officer@example.com");
        var complaintId = await SubmitAsync(citizenClient, "Needs an officer assigned");

        await RefreshCsrfAsync(client);
        using (var assign = await client.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/assign",
                   new { departmentId = 1, officerId, note = "Assign before disable try" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        }

        await RefreshCsrfAsync(client);
        using (var disableBlocked = await client.PostAsync(
                   $"/api/v1/admin/officers/{officerId}/disable",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Conflict, disableBlocked.StatusCode);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            // Soft-deleted Assigned work must not block disable (EC-37).
            await db.Database.ExecuteSqlAsync(
                $"UPDATE complaints SET deleted_at = UTC_TIMESTAMP(6) WHERE id = {complaintId}",
                TestContext.Current.CancellationToken);
        }

        await RefreshCsrfAsync(client);
        using (var disableOk = await client.PostAsync(
                   $"/api/v1/admin/officers/{officerId}/disable",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, disableOk.StatusCode);
            using var body = JsonDocument.Parse(
                await disableOk.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.False(body.RootElement.GetProperty("enabled").GetBoolean());
        }

        await RefreshCsrfAsync(client);
        using (var enable = await client.PostAsync(
                   $"/api/v1/admin/officers/{officerId}/enable",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, enable.StatusCode);
            using var body = JsonDocument.Parse(
                await enable.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.True(body.RootElement.GetProperty("enabled").GetBoolean());
        }

        using var listed = await client.GetAsync(
            "/api/v1/admin/officers?departmentId=1",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        using var listDoc = JsonDocument.Parse(
            await listed.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Contains(
            listDoc.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == officerId);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var events = await db.AdministrationEvents.AsNoTracking()
                .Where(e => e.TargetUserId == officerId)
                .Select(e => e.EventCode)
                .ToListAsync(TestContext.Current.CancellationToken);
            Assert.Contains(AdministrationEventCode.OfficerCreated, events);
            Assert.Contains(AdministrationEventCode.OfficerDisabled, events);
            Assert.Contains(AdministrationEventCode.OfficerEnabled, events);
            Assert.All(
                await db.AdministrationEvents.AsNoTracking()
                    .Where(e => e.TargetUserId == officerId)
                    .ToListAsync(TestContext.Current.CancellationToken),
                e => Assert.Null(e.Note));
        }
    }

    private static async Task SeedAdministratorAsync(CivicPulseApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        db.Users.Add(
            User.CreateAdministrator(
                AdminEmail,
                hasher.Hash(AdminPassword),
                "Phase Six Admin",
                time.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SignInAsync(HttpClient client, string email, string password)
    {
        await RefreshCsrfAsync(client);
        using var login = await ApiTestHelpers.SignInAsync(
            client, email, password, TestContext.Current.CancellationToken);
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
                       password = CitizenPassword,
                       passwordConfirmation = CitizenPassword,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        }

        await SignInAsync(client, email, CitizenPassword);
    }

    private static async Task RefreshCsrfAsync(HttpClient client)
    {
        var token = await ApiTestHelpers.ReadCsrfTokenAsync(client, TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
    }

    private static async Task<long> SubmitAsync(HttpClient client, string title)
    {
        using var form = BuildSubmitForm(title);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/complaints") { Content = form };
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("id").GetInt64();
    }

    private static MultipartFormDataContent BuildSubmitForm(string title)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("1"), "categoryId" },
            { new StringContent(title), "title" },
            { new StringContent("Large pothole causing traffic delay here"), "description" },
            { new StringContent("Near the main gate entrance"), "address" },
            { new StringContent("26.9124"), "latitude" },
            { new StringContent("75.7873"), "longitude" },
            { new StringContent("false"), "anonymous" },
        };
        var file = new ByteArrayContent(DrawJpeg());
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "photo", "photo.jpg");
        return form;
    }

    private static byte[] DrawJpeg()
    {
        using var bitmap = new SKBitmap(new SKImageInfo(64, 64, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.SteelBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return encoded!.ToArray();
    }
}
