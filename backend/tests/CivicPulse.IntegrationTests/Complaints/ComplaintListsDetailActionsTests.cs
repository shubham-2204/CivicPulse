using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Contracts;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace CivicPulse.IntegrationTests.Complaints;

[Collection("civicpulse-db")]
public sealed class ComplaintListsDetailActionsTests
{
    private readonly DatabaseFixture _fixture;

    public ComplaintListsDetailActionsTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-113")]
    [Trait("Req", "API-19")]
    public async Task Me_complaints_returns_page_counts_and_ignores_filter_for_counts()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInAsync(client, "lister@example.com");

        await SubmitAsync(client, "First pothole title");
        await SubmitAsync(client, "Second pothole title");

        using var filtered = await client.GetAsync(
            "/api/v1/me/complaints?status=REPORTED&q=First&page=0",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);
        using var doc = JsonDocument.Parse(
            await filtered.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, doc.RootElement.GetProperty("page").GetProperty("items").GetArrayLength());
        Assert.Equal(2, doc.RootElement.GetProperty("counts").GetProperty("REPORTED").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("counts").GetProperty("CLOSED").GetInt32());
    }

    [Fact]
    [Trait("Req", "IMP-113")]
    [Trait("Req", "API-20")]
    public async Task Me_deleted_lists_soft_deleted_only()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInAsync(client, "deleter@example.com");
        var id = await SubmitAsync(client, "Delete me soon please");

        await RefreshCsrfAsync(client);
        using (var del = await client.PostAsync(
                   $"/api/v1/complaints/{id}/delete", null, TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
        }

        using var active = await client.GetAsync("/api/v1/me/complaints", TestContext.Current.CancellationToken);
        using var activeDoc = JsonDocument.Parse(
            await active.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, activeDoc.RootElement.GetProperty("page").GetProperty("items").GetArrayLength());

        using var deleted = await client.GetAsync(
            "/api/v1/me/complaints/deleted",
            TestContext.Current.CancellationToken);
        using var deletedDoc = JsonDocument.Parse(
            await deleted.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, deletedDoc.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal(id, deletedDoc.RootElement.GetProperty("items")[0].GetProperty("id").GetInt64());
    }

    [Fact]
    [Trait("Req", "IMP-114")]
    [Trait("Req", "API-23")]
    public async Task Detail_returns_owner_shape_actions_and_golden()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInAsync(client, "detailer@example.com");
        var id = await SubmitAsync(client, "Detail title here");

        using var response = await client.GetAsync(
            $"/api/v1/complaints/{id}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("YOU", doc.RootElement.GetProperty("reportedBy").GetString());
        Assert.Contains(
            doc.RootElement.GetProperty("actions").EnumerateArray().Select(a => a.GetString()),
            a => a == "delete");
        Assert.True(doc.RootElement.GetProperty("evidence").GetArrayLength() >= 1);
        Assert.True(doc.RootElement.GetProperty("timeline").GetArrayLength() >= 1);

        var normalized = NormalizeDetail(json);
        await GoldenJson.AssertMatchesAsync(
            "complaint.detail.get.json",
            normalized,
            TestContext.Current.CancellationToken);
    }

    [Fact]
    [Trait("Req", "IMP-115")]
    [Trait("Req", "API-24")]
    public async Task Evidence_bytes_serve_headers_and_refuse_deleted()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInAsync(client, "evidence@example.com");
        var id = await SubmitAsync(client, "Evidence title here");

        long evidenceId;
        using (var detail = await client.GetAsync($"/api/v1/complaints/{id}", TestContext.Current.CancellationToken))
        using (var doc = JsonDocument.Parse(await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)))
        {
            evidenceId = doc.RootElement.GetProperty("evidence")[0].GetProperty("id").GetInt64();
        }

        using var ok = await client.GetAsync(
            $"/api/v1/complaints/{id}/evidence/{evidenceId}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("image/jpeg", ok.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store, private", ok.Headers.CacheControl?.ToString());
        Assert.True(ok.Headers.TryGetValues("X-Content-Type-Options", out var nosniff));
        Assert.Contains(nosniff, v => v.Contains("nosniff", StringComparison.OrdinalIgnoreCase));
        Assert.True((await ok.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken)).Length > 0);

        await RefreshCsrfAsync(client);
        using var del = await client.PostAsync(
            $"/api/v1/complaints/{id}/delete", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, del.StatusCode);

        using var gone = await client.GetAsync(
            $"/api/v1/complaints/{id}/evidence/{evidenceId}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    [Trait("Req", "IMP-116")]
    public async Task Confirm_reopen_delete_restore_follow_check_order()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await RegisterAndSignInAsync(client, "actor@example.com");
        var id = await SubmitAsync(client, "Lifecycle action title");

        long officerId;
        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            var connection = db.Database.GetDbConnection();
            officerId = await SqlTestData.InsertOfficerAsync(
                connection, "life-officer@example.com", 1, TestContext.Current.CancellationToken);
            await SqlTestData.ForceResolvedAsync(connection, id, officerId, TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertEvidenceAsync(
                connection, id, "REPAIR", DrawJpeg(), TestContext.Current.CancellationToken);
        }

        await RefreshCsrfAsync(client);
        using (var confirm = await client.PostAsync(
                   $"/api/v1/complaints/{id}/confirm", null, TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
            using var body = JsonDocument.Parse(
                await confirm.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("CLOSED", body.RootElement.GetProperty("status").GetString());
        }

        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            await SqlTestData.ForceResolvedAsync(
                db.Database.GetDbConnection(), id, officerId, TestContext.Current.CancellationToken);
        }

        await RefreshCsrfAsync(client);
        using (var reopen = await client.PostAsJsonAsync(
                   $"/api/v1/complaints/{id}/reopen",
                   new { note = "Still broken after repair" },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, reopen.StatusCode);
            using var body = JsonDocument.Parse(
                await reopen.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("IN_PROGRESS", body.RootElement.GetProperty("status").GetString());
        }

        await RefreshCsrfAsync(client);
        using (var delete = await client.PostAsync(
                   $"/api/v1/complaints/{id}/delete", null, TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        }

        using (var detail = await client.GetAsync($"/api/v1/complaints/{id}", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        }

        await RefreshCsrfAsync(client);
        using var restore = await client.PostAsync(
            $"/api/v1/complaints/{id}/restore", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        using var restored = JsonDocument.Parse(
            await restore.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.False(restored.RootElement.GetProperty("deleted").GetBoolean());
    }

    private static string NormalizeDetail(string json)
    {
        var root = JsonNode.Parse(json)!.AsObject();
        root["id"] = 1;
        root["reference"] = "CP-FIXED-REF";
        foreach (var key in new[] { "dueAt", "createdAt", "updatedAt" })
        {
            root[key] = "2026-01-01T00:00:00Z";
        }

        var evidence = new JsonArray();
        foreach (var item in root["evidence"]!.AsArray())
        {
            evidence.Add(new JsonObject
            {
                ["id"] = 1,
                ["purpose"] = item!["purpose"]!.GetValue<string>(),
                ["contentType"] = item["contentType"]!.GetValue<string>(),
                ["width"] = 64,
                ["height"] = 64,
                ["createdAt"] = "2026-01-01T00:00:00Z",
                ["url"] = "/api/v1/complaints/1/evidence/1",
            });
        }

        root["evidence"] = evidence;

        var timeline = new JsonArray();
        foreach (var item in root["timeline"]!.AsArray())
        {
            timeline.Add(new JsonObject
            {
                ["id"] = 1,
                ["eventCode"] = item!["eventCode"]!.GetValue<string>(),
                ["toStatus"] = item["toStatus"]!.GetValue<string>(),
                ["note"] = item["note"]?.DeepClone(),
                ["noteKind"] = item["noteKind"]!.GetValue<string>(),
                ["subjectName"] = item["subjectName"]?.DeepClone(),
                ["actorName"] = item["actorName"]!.GetValue<string>(),
                ["actorIsAnonymous"] = item["actorIsAnonymous"]!.GetValue<bool>(),
                ["createdAt"] = "2026-01-01T00:00:00Z",
            });
        }

        root["timeline"] = timeline;
        return root.ToJsonString();
    }

    private static async Task RegisterAndSignInAsync(HttpClient client, string email)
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
