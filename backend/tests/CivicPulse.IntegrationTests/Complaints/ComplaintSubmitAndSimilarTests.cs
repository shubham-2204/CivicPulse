using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace CivicPulse.IntegrationTests.Complaints;

[Collection("civicpulse-db")]
public sealed class ComplaintSubmitAndSimilarTests
{
    private readonly DatabaseFixture _fixture;

    public ComplaintSubmitAndSimilarTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-111")]
    [Trait("Req", "API-17")]
    public async Task Submit_creates_complaint_evidence_and_reported_event()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });

        await RegisterAndSignInAsync(client, "submitter@example.com");

        using var form = BuildSubmitForm(categoryId: 1, lat: 26.9124, lon: 75.7873);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/complaints") { Content = form };

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var id = body.RootElement.GetProperty("id").GetInt64();
        Assert.Equal("REPORTED", body.RootElement.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("reference").GetString()));

        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        Assert.Equal(1, await db.ComplaintEvidence.CountAsync(e => e.ComplaintId == id, TestContext.Current.CancellationToken));
        Assert.Equal(1, await db.ComplaintEvents.CountAsync(e => e.ComplaintId == id, TestContext.Current.CancellationToken));
        var complaint = await db.Complaints.SingleAsync(c => c.Id == id, TestContext.Current.CancellationToken);
        Assert.Equal(complaint.Id, complaint.IssueRootId);
    }

    [Fact]
    [Trait("Req", "IMP-110")]
    [Trait("Req", "API-16")]
    public async Task Similar_returns_nearby_same_category_and_excludes_far_deleted_rejected()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        long nearId;
        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            var connection = db.Database.GetDbConnection();
            var citizen = await SqlTestData.InsertCitizenAsync(
                connection, "similar-owner@example.com", TestContext.Current.CancellationToken);
            nearId = await SqlTestData.InsertComplaintAsync(
                connection,
                citizen,
                "CP-2026-SIMNEAR00001",
                latitude: 26.9124,
                longitude: 75.7873,
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                citizen,
                "CP-2026-SIMFAR000001",
                latitude: 26.9124 + (251.0 / 111_320.0),
                longitude: 75.7873,
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                citizen,
                "CP-2026-SIMDEL000001",
                latitude: 26.9124,
                longitude: 75.7873,
                deleted: true,
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                citizen,
                "CP-2026-SIMREJ000001",
                status: "REJECTED",
                latitude: 26.9124,
                longitude: 75.7873,
                cancellationToken: TestContext.Current.CancellationToken);
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                citizen,
                "CP-2026-SIMCAT000001",
                latitude: 26.9124,
                longitude: 75.7873,
                categoryId: 2,
                departmentId: 2,
                cancellationToken: TestContext.Current.CancellationToken);
        }

        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAndSignInAsync(client, "similar-caller@example.com");

        using var response = await client.GetAsync(
            "/api/v1/complaints/similar?categoryId=1&lat=26.9124&lon=75.7873",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var items = document.RootElement.GetProperty("items");
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(nearId, items[0].GetProperty("id").GetInt64());
        Assert.True(items[0].GetProperty("canLink").GetBoolean());
        Assert.Equal("LOW", items[0].GetProperty("priority").GetString());
    }

    [Fact]
    [Trait("Req", "IMP-110")]
    [Trait("Req", "API-16")]
    [Trait("Req", "BR-PRI-01")]
    public async Task Similar_priority_uses_issue_distinct_reporter_fingerprints()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        long firstId;
        await using (var setup = _fixture.CreateProvider())
        await using (var scope = setup.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
            var connection = db.Database.GetDbConnection();
            var first = await SqlTestData.InsertCitizenAsync(
                connection, "similar-pri-a@example.com", TestContext.Current.CancellationToken);
            var second = await SqlTestData.InsertCitizenAsync(
                connection, "similar-pri-b@example.com", TestContext.Current.CancellationToken);
            firstId = await SqlTestData.InsertComplaintAsync(
                connection,
                first,
                "CP-2026-SIMPRI000001",
                latitude: 26.9124,
                longitude: 75.7873,
                fingerprint: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                cancellationToken: TestContext.Current.CancellationToken);
            var linkedId = await SqlTestData.InsertComplaintAsync(
                connection,
                second,
                "CP-2026-SIMPRI000002",
                latitude: 26.9124,
                longitude: 75.7873,
                fingerprint: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                cancellationToken: TestContext.Current.CancellationToken);
            await SqlTestData.SetIssueRootAsync(
                connection, linkedId, firstId, TestContext.Current.CancellationToken);
        }

        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAndSignInAsync(client, "similar-pri-caller@example.com");

        using var response = await client.GetAsync(
            "/api/v1/complaints/similar?categoryId=1&lat=26.9124&lon=75.7873",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var items = document.RootElement.GetProperty("items");
        Assert.Equal(2, items.GetArrayLength());
        Assert.Equal("MEDIUM", items[0].GetProperty("priority").GetString());
        Assert.Equal("MEDIUM", items[1].GetProperty("priority").GetString());
    }

    [Fact]
    [Trait("Req", "IMP-112")]
    [Trait("Req", "API-18")]
    public async Task Put_edit_returns_405_for_owner()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAndSignInAsync(client, "editor@example.com");

        long complaintId;
        using (var form = BuildSubmitForm(1, 26.91, 75.78))
        using (var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/complaints") { Content = form })
        {
            using var created = await client.SendAsync(create, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            using var createdBody = JsonDocument.Parse(
                await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            complaintId = createdBody.RootElement.GetProperty("id").GetInt64();
        }

        await RefreshCsrfAsync(client);
        using var put = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/complaints/{complaintId}")
        {
            Content = JsonContent.Create(new { title = "nope" }),
        };
        using var response = await client.SendAsync(put, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.True(response.Content.Headers.TryGetValues("Allow", out var allow));
        Assert.Contains(allow, v => v.Contains("GET", StringComparison.Ordinal));

        using var problem = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("EDIT_NOT_ALLOWED", problem.RootElement.GetProperty("code").GetString());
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
            client,
            email,
            "password12",
            TestContext.Current.CancellationToken);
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

    private static MultipartFormDataContent BuildSubmitForm(long categoryId, double lat, double lon)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(categoryId.ToString(System.Globalization.CultureInfo.InvariantCulture)), "categoryId" },
            { new StringContent("Pothole near gate"), "title" },
            { new StringContent("Large pothole causing traffic delay here"), "description" },
            { new StringContent("Near the main gate entrance"), "address" },
            { new StringContent(lat.ToString(System.Globalization.CultureInfo.InvariantCulture)), "latitude" },
            { new StringContent(lon.ToString(System.Globalization.CultureInfo.InvariantCulture)), "longitude" },
            { new StringContent("false"), "anonymous" },
        };

        var photo = DrawJpeg();
        var file = new ByteArrayContent(photo);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "photo", "photo.jpg");
        return form;
    }

    private static byte[] DrawJpeg()
    {
        using var bitmap = new SKBitmap(new SKImageInfo(64, 64, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Orange);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return encoded!.ToArray();
    }
}
