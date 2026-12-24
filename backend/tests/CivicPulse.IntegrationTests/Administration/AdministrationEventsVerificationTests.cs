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
public sealed class AdministrationEventsVerificationTests
{
    private const string AdminEmail = "events-admin@example.com";
    private const string AdminPassword = "password12";

    private readonly DatabaseFixture _fixture;

    public AdministrationEventsVerificationTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-139")]
    [Trait("Req", "BR-AUD-06")]
    public async Task Events_written_only_for_officer_create_enable_disable_and_match_schema()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await SeedAdministratorAsync(factory);
        await SignInAsync(client);

        long officerId;
        using (var create = await client.PostAsJsonAsync(
                   "/api/v1/admin/officers",
                   new
                   {
                       displayName = "Audit Officer",
                       email = "audit-officer@example.com",
                       password = "password12",
                       departmentId = 1,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            using var body = JsonDocument.Parse(
                await create.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            officerId = body.RootElement.GetProperty("id").GetInt64();
            AssertNoAdminEventLeak(body.RootElement);
        }

        using var citizenClient = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInCitizenAsync(citizenClient, "events-citizen@example.com");
        var complaintId = await SubmitAsync(citizenClient);

        await RefreshCsrfAsync(client);
        using (var assign = await client.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/assign",
                   new { departmentId = 1, officerId, note = "Please handle this now" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        }

        await RefreshCsrfAsync(client);
        using (var disable = await client.PostAsync(
                   $"/api/v1/admin/officers/{officerId}/disable",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Conflict, disable.StatusCode);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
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
        }

        await RefreshCsrfAsync(client);
        using (var enable = await client.PostAsync(
                   $"/api/v1/admin/officers/{officerId}/enable",
                   null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, enable.StatusCode);
        }

        using var dashboard = await client.GetAsync(
            "/api/v1/admin/dashboard",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
        using (var dashDoc = JsonDocument.Parse(
                   await dashboard.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)))
        {
            AssertNoAdminEventLeak(dashDoc.RootElement);
        }

        using var officers = await client.GetAsync(
            "/api/v1/admin/officers",
            TestContext.Current.CancellationToken);
        using (var officersDoc = JsonDocument.Parse(
                   await officers.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)))
        {
            AssertNoAdminEventLeak(officersDoc.RootElement);
        }

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var columns = connection.CreateCommand();
            columns.CommandText =
                """
                SELECT COLUMN_NAME
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'administration_events'
                ORDER BY ORDINAL_POSITION
                """;
            var names = new List<string>();
            await using var reader = await columns.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                names.Add(reader.GetString(0));
            }

            Assert.Equal(
                ["id", "event_code", "actor_user_id", "target_user_id", "note", "created_at"],
                names);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var rows = await db.AdministrationEvents.AsNoTracking()
                .Where(e => e.TargetUserId == officerId)
                .OrderBy(e => e.Id)
                .ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(3, rows.Count);
            Assert.Equal(AdministrationEventCode.OfficerCreated, rows[0].EventCode);
            Assert.Equal(AdministrationEventCode.OfficerDisabled, rows[1].EventCode);
            Assert.Equal(AdministrationEventCode.OfficerEnabled, rows[2].EventCode);
            Assert.All(rows, row =>
            {
                Assert.Null(row.Note);
                Assert.True(row.ActorUserId > 0);
                Assert.Equal(officerId, row.TargetUserId);
            });
        }
    }

    [Fact]
    [Trait("Req", "DBO-02")]
    [Trait("Req", "IMP-133")]
    [Trait("Req", "IMP-139")]
    public async Task Administration_notes_persist_null_for_blank_inputs_and_trimmed_text_for_non_empty()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var adminClient = factory.CreateClient(new() { HandleCookies = true });
        await SeedAdministratorAsync(factory);
        await SignInAsync(adminClient);

        long adminId;
        long officerId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            adminId = await db.Users.Where(u => u.Email == AdminEmail)
                .Select(u => u.Id)
                .SingleAsync(TestContext.Current.CancellationToken);
        }

        using (var create = await adminClient.PostAsJsonAsync(
                   "/api/v1/admin/officers",
                   new
                   {
                       displayName = "Note Check Officer",
                       email = "note-officer@example.com",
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

        var now = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            db.AdministrationEvents.AddRange(
                AdministrationEvent.Create(AdministrationEventCode.OfficerDisabled, adminId, officerId, now, null),
                AdministrationEvent.Create(AdministrationEventCode.OfficerEnabled, adminId, officerId, now, string.Empty),
                AdministrationEvent.Create(AdministrationEventCode.OfficerDisabled, adminId, officerId, now, "   \t\r\n "),
                AdministrationEvent.Create(AdministrationEventCode.OfficerEnabled, adminId, officerId, now, "  Verified admin note  "));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var cmd = connection.CreateCommand();
            cmd.CommandText =
                """
                SELECT note IS NULL, note
                FROM administration_events
                WHERE target_user_id = @officerId
                ORDER BY id
                """;
            cmd.Parameters.AddWithValue("@officerId", officerId);

            var persisted = new List<(bool IsNull, string? Value)>();
            await using var reader = await cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                persisted.Add((reader.GetBoolean(0), await reader.IsDBNullAsync(1, TestContext.Current.CancellationToken) ? null : reader.GetString(1)));
            }

            // 1 API-created row + 3 null/empty/whitespace rows = SQL NULL; 5th non-empty row = trimmed string.
            Assert.Equal(5, persisted.Count);
            Assert.All(persisted.Take(4), row =>
            {
                Assert.True(row.IsNull);
                Assert.Null(row.Value);
            });
            Assert.False(persisted[4].IsNull);
            Assert.Equal("Verified admin note", persisted[4].Value);
        }

        // Administrator assign/reject API paths reject null/empty/whitespace notes and trim non-empty notes.
        using var citizenClient = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInCitizenAsync(citizenClient, "dbo02-citizen@example.com");
        var complaintId = await SubmitAsync(citizenClient);

        foreach (var blank in new string?[] { null, string.Empty, "     " })
        {
            await RefreshCsrfAsync(adminClient);
            using var badAssign = await adminClient.PostAsJsonAsync(
                $"/api/v1/complaints/{complaintId}/assign",
                new { departmentId = 1, officerId, note = blank },
                TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.BadRequest, badAssign.StatusCode);
        }

        await RefreshCsrfAsync(adminClient);
        using (var okAssign = await adminClient.PostAsJsonAsync(
                   $"/api/v1/complaints/{complaintId}/assign",
                   new { departmentId = 1, officerId, note = "  Assigning to Ward 1 team  " },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, okAssign.StatusCode);
        }

        using var detail = await adminClient.GetAsync(
            $"/api/v1/complaints/{complaintId}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        using var detailDoc = JsonDocument.Parse(
            await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var assignedEvent = detailDoc.RootElement.GetProperty("timeline")
            .EnumerateArray()
            .Single(e => e.GetProperty("eventCode").GetString() == "ASSIGNED");
        Assert.Equal("Assigning to Ward 1 team", assignedEvent.GetProperty("note").GetString());
    }

    private static void AssertNoAdminEventLeak(JsonElement element)
    {
        var json = element.GetRawText();
        Assert.DoesNotContain("OFFICER_CREATED", json, StringComparison.Ordinal);
        Assert.DoesNotContain("OFFICER_ENABLED", json, StringComparison.Ordinal);
        Assert.DoesNotContain("OFFICER_DISABLED", json, StringComparison.Ordinal);
        Assert.DoesNotContain("administration_events", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("administrationEvents", json, StringComparison.Ordinal);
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
                "Events Admin",
                time.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task SignInAsync(HttpClient client)
    {
        await RefreshCsrfAsync(client);
        using var login = await ApiTestHelpers.SignInAsync(
            client, AdminEmail, AdminPassword, TestContext.Current.CancellationToken);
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

        await RefreshCsrfAsync(client);
        using var login = await ApiTestHelpers.SignInAsync(
            client, email, "password12", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await RefreshCsrfAsync(client);
    }

    private static async Task RefreshCsrfAsync(HttpClient client)
    {
        var token = await ApiTestHelpers.ReadCsrfTokenAsync(client, TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
    }

    private static async Task<long> SubmitAsync(HttpClient client)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent("1"), "categoryId" },
            { new StringContent("Audit assignment title"), "title" },
            { new StringContent("Large pothole causing traffic delay here"), "description" },
            { new StringContent("Near the main gate entrance"), "address" },
            { new StringContent("26.9124"), "latitude" },
            { new StringContent("75.7873"), "longitude" },
            { new StringContent("false"), "anonymous" },
        };
        var file = new ByteArrayContent(DrawJpeg());
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "photo", "photo.jpg");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/complaints") { Content = form };
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("id").GetInt64();
    }

    private static byte[] DrawJpeg()
    {
        using var bitmap = new SkiaSharp.SKBitmap(
            new SkiaSharp.SKImageInfo(64, 64, SkiaSharp.SKColorType.Rgba8888, SkiaSharp.SKAlphaType.Premul));
        using var canvas = new SkiaSharp.SKCanvas(bitmap);
        canvas.Clear(SkiaSharp.SKColors.SteelBlue);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 90);
        return encoded!.ToArray();
    }
}
