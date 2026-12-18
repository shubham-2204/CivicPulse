using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace CivicPulse.IntegrationTests.Officer;

internal static class OfficerTestSupport
{
    internal const string AdminEmail = "phase7-admin@example.com";
    internal const string AdminPassword = "password12";
    internal const string OfficerPassword = "password12";
    internal const string CitizenPassword = "password12";
    internal const string ValidNote = "Crew is on site now";

    internal static async Task SeedAdministratorAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        db.Users.Add(
            User.CreateAdministrator(
                AdminEmail,
                hasher.Hash(AdminPassword),
                "Phase Seven Admin",
                time.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    internal static async Task SignInAsync(HttpClient client, string email, string password)
    {
        await RefreshCsrfAsync(client);
        using var login = await ApiTestHelpers.SignInAsync(
            client, email, password, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await RefreshCsrfAsync(client);
    }

    internal static async Task RegisterAndSignInCitizenAsync(HttpClient client, string email)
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

    internal static async Task RefreshCsrfAsync(HttpClient client)
    {
        var token = await ApiTestHelpers.ReadCsrfTokenAsync(client, TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
    }

    internal static async Task<long> CreateOfficerAsync(
        HttpClient admin,
        string name,
        string email,
        long departmentId = 1)
    {
        await RefreshCsrfAsync(admin);
        using var create = await admin.PostAsJsonAsync(
            "/api/v1/admin/officers",
            new { displayName = name, email, password = OfficerPassword, departmentId },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var body = JsonDocument.Parse(
            await create.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("id").GetInt64();
    }

    internal static async Task<long> SubmitAsync(HttpClient citizen, string title, bool anonymous = false)
    {
        using var form = BuildSubmitForm(title, anonymous);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/complaints") { Content = form };
        using var response = await citizen.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("id").GetInt64();
    }

    internal static async Task AssignAsync(
        HttpClient admin,
        long complaintId,
        long officerId,
        long departmentId = 1)
    {
        await RefreshCsrfAsync(admin);
        using var assign = await admin.PostAsJsonAsync(
            $"/api/v1/complaints/{complaintId}/assign",
            new { departmentId, officerId, note = "Please handle this report" },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
    }

    internal static async Task StartAsync(HttpClient officer, long complaintId)
    {
        await RefreshCsrfAsync(officer);
        using var start = await officer.PostAsJsonAsync(
            $"/api/v1/complaints/{complaintId}/start",
            new { note = ValidNote },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
    }

    internal static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code)
    {
        Assert.Equal(status, response.StatusCode);
        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(code, doc.RootElement.GetProperty("code").GetString());
    }

    internal static MultipartFormDataContent BuildSubmitForm(string title, bool anonymous = false)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("1"), "categoryId" },
            { new StringContent(title), "title" },
            { new StringContent("Large pothole causing traffic delay here"), "description" },
            { new StringContent("Near the main gate entrance"), "address" },
            { new StringContent("26.9124"), "latitude" },
            { new StringContent("75.7873"), "longitude" },
            { new StringContent(anonymous ? "true" : "false"), "anonymous" },
        };
        var file = new ByteArrayContent(DrawJpeg());
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "photo", "photo.jpg");
        return form;
    }

    internal static MultipartFormDataContent BuildResolveForm(string? note, byte[]? photo)
    {
        var form = new MultipartFormDataContent();
        if (note is not null)
        {
            form.Add(new StringContent(note), "note");
        }

        if (photo is not null)
        {
            var file = new ByteArrayContent(photo);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(file, "photo", "repair.jpg");
        }

        return form;
    }

    internal static byte[] DrawJpeg(SKColor? color = null)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(64, 64, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(color ?? SKColors.SteelBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return encoded!.ToArray();
    }
}
