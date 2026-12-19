using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SkiaSharp;

namespace CivicPulse.IntegrationTests.Complaints;

[Collection("civicpulse-db")]
public sealed class ReferenceCollisionTests
{
    private readonly DatabaseFixture _fixture;

    public ReferenceCollisionTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private int CurrentYear => _fixture.TimeProvider.GetUtcNow().UtcDateTime.Year;

    [Fact]
    [Trait("Req", "DBO-01")]
    [Trait("Req", "IMP-111")]
    public async Task First_attempt_succeeds_on_single_reference_draw()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        var random = new CountingScriptedRandomSource("010203040506");

        await using var baseFactory = _fixture.CreateApiFactory();
        await using var factory = WithRandomSource(baseFactory, random);
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });

        await RegisterAndSignInAsync(client, "dbo01-first@example.com");

        using var form = BuildSubmitForm();
        using var response = await client.PostAsync(
            "/api/v1/complaints",
            form,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1, random.Draws);

        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal($"CP-{CurrentYear:D4}-010203040506", body.RootElement.GetProperty("reference").GetString());

        await AssertRowCountsAsync(expectedComplaints: 1, expectedEvidence: 1, expectedEvents: 1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [Trait("Req", "DBO-01")]
    [Trait("Req", "IMP-111")]
    public async Task Reference_collisions_within_limit_retry_and_succeed_without_partial_rows(int collisions)
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);

        await SeedExistingReferencesAsync(
            "dbo01-seed@example.com",
            collisions == 1
                ? [$"CP-{CurrentYear:D4}-AAAAAAAAAAAA"]
                : [$"CP-{CurrentYear:D4}-AAAAAAAAAAAA", $"CP-{CurrentYear:D4}-BBBBBBBBBBBB"]);

        var hexDraws = collisions == 1
            ? new[] { "AAAAAAAAAAAA", "CCCCCCCCCCCC" }
            : new[] { "AAAAAAAAAAAA", "BBBBBBBBBBBB", "CCCCCCCCCCCC" };
        var random = new CountingScriptedRandomSource(hexDraws);

        await using var baseFactory = _fixture.CreateApiFactory();
        await using var factory = WithRandomSource(baseFactory, random);
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });

        await RegisterAndSignInAsync(client, "dbo01-retry@example.com");

        using var form = BuildSubmitForm();
        using var response = await client.PostAsync(
            "/api/v1/complaints",
            form,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(collisions + 1, random.Draws);

        using var body = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal($"CP-{CurrentYear:D4}-CCCCCCCCCCCC", body.RootElement.GetProperty("reference").GetString());

        // Only the seeded complaints plus the single committed submission exist; zero partial evidence/events.
        await AssertRowCountsAsync(
            expectedComplaints: collisions + 1,
            expectedEvidence: 1,
            expectedEvents: 1);
    }

    [Fact]
    [Trait("Req", "DBO-01")]
    [Trait("Req", "IMP-111")]
    public async Task Three_reference_collisions_exhaust_retry_limit_and_return_generic_error()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);

        await SeedExistingReferencesAsync(
            "dbo01-exhaust-seed@example.com",
            [
                $"CP-{CurrentYear:D4}-111111111111",
                $"CP-{CurrentYear:D4}-222222222222",
                $"CP-{CurrentYear:D4}-333333333333",
            ]);

        var random = new CountingScriptedRandomSource(
            "111111111111",
            "222222222222",
            "333333333333",
            "444444444444");

        await using var baseFactory = _fixture.CreateApiFactory();
        await using var factory = WithRandomSource(baseFactory, random);
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });

        await RegisterAndSignInAsync(client, "dbo01-exhaust@example.com");

        using var form = BuildSubmitForm();
        using var response = await client.PostAsync(
            "/api/v1/complaints",
            form,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(3, random.Draws);

        var rawBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        AssertNoInternalDatabaseLeak(rawBody);

        using var problem = JsonDocument.Parse(rawBody);
        Assert.Equal("INTERNAL_ERROR", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal("Please try again in a moment.", problem.RootElement.GetProperty("detail").GetString());

        // Zero new complaints, zero evidence rows, zero event rows.
        await AssertRowCountsAsync(expectedComplaints: 3, expectedEvidence: 0, expectedEvents: 0);
    }

    [Fact]
    [Trait("Req", "DBO-01")]
    [Trait("Req", "IMP-111")]
    public async Task Unrelated_database_error_is_not_retried_and_leaves_no_partial_rows()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);

        var random = new CountingScriptedRandomSource("555555555555", "666666666666");
        var nowUtc = _fixture.TimeProvider.GetUtcNow().UtcDateTime;

        await using var baseFactory = _fixture.CreateApiFactory();
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IRandomSource>();
                services.AddSingleton<IRandomSource>(random);

                services.RemoveAll<ITransactionRunner>();
                services.AddScoped<ITransactionRunner>(sp =>
                    new FaultAfterFirstSaveTransactionRunner(
                        new EfTransactionRunner(sp.GetRequiredService<CivicPulseDbContext>()),
                        sp.GetRequiredService<CivicPulseDbContext>(),
                        nowUtc));
            });
        });

        using var client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAndSignInAsync(client, "dbo01-unrelated@example.com");

        using var form = BuildSubmitForm();
        using var response = await client.PostAsync(
            "/api/v1/complaints",
            form,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(1, random.Draws);

        var rawBody = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        AssertNoInternalDatabaseLeak(rawBody);

        using var problem = JsonDocument.Parse(rawBody);
        Assert.Equal("INTERNAL_ERROR", problem.RootElement.GetProperty("code").GetString());

        // Even though the complaint row had already been flushed inside the transaction before the failure,
        // transaction rollback left zero rows behind.
        await AssertRowCountsAsync(expectedComplaints: 0, expectedEvidence: 0, expectedEvents: 0);
    }

    [Fact]
    [Trait("Req", "DBO-01")]
    public async Task Real_mysql_duplicate_key_on_other_unique_index_is_not_classified_as_reference_collision()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);

        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        var classifier = scope.ServiceProvider.GetRequiredService<IDatabaseErrorClassifier>();

        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();
        _ = await SqlTestData.InsertCitizenAsync(
            connection,
            "dup-other@example.com",
            TestContext.Current.CancellationToken);

        db.Users.Add(CivicPulse.Domain.Entities.User.CreateCitizen(
            "dup-other@example.com",
            "Duplicate Citizen",
            "hash",
            _fixture.TimeProvider.GetUtcNow().UtcDateTime));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(
            () => db.SaveChangesAsync(TestContext.Current.CancellationToken));

        Assert.False(classifier.IsUniqueConstraintViolation(ex, "UX_complaints_reference"));
        Assert.True(classifier.IsUniqueConstraintViolation(ex, "UX_users_email"));
    }

    private static Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> WithRandomSource(
        CivicPulseApiFactory baseFactory,
        IRandomSource random) =>
        baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IRandomSource>();
                services.AddSingleton(random);
            });
        });

    private async Task SeedExistingReferencesAsync(string email, IReadOnlyList<string> references)
    {
        await using var setup = _fixture.CreateProvider();
        await using var scope = setup.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();
        var citizenId = await SqlTestData.InsertCitizenAsync(
            connection,
            email,
            TestContext.Current.CancellationToken);

        foreach (var reference in references)
        {
            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                citizenId,
                reference,
                cancellationToken: TestContext.Current.CancellationToken);
        }
    }

    private async Task AssertRowCountsAsync(int expectedComplaints, int expectedEvidence, int expectedEvents)
    {
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();

        Assert.Equal(expectedComplaints, await db.Complaints.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(expectedEvidence, await db.ComplaintEvidence.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(expectedEvidence, await db.EvidenceContents.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(expectedEvents, await db.ComplaintEvents.CountAsync(TestContext.Current.CancellationToken));
    }

    private static void AssertNoInternalDatabaseLeak(string body)
    {
        Assert.DoesNotContain("UX_complaints_reference", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Duplicate entry", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("1062", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("MySql", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("INSERT INTO", body, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task RegisterAndSignInAsync(HttpClient client, string email)
    {
        await RefreshCsrfAsync(client);
        using (var register = await client.PostAsJsonAsync(
                   "/api/v1/auth/register",
                   new
                   {
                       displayName = "Submitter",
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

    private static MultipartFormDataContent BuildSubmitForm()
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("1"), "categoryId" },
            { new StringContent("Broken streetlight pole"), "title" },
            { new StringContent("Streetlight pole sparking near the main intersection"), "description" },
            { new StringContent("MI Road crossing, Jaipur"), "address" },
            { new StringContent(26.9124.ToString(CultureInfo.InvariantCulture)), "latitude" },
            { new StringContent(75.7873.ToString(CultureInfo.InvariantCulture)), "longitude" },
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
        canvas.Clear(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return encoded!.ToArray();
    }

    private sealed class CountingScriptedRandomSource : IRandomSource
    {
        private readonly byte[][] _scripts;
        private int _draws;

        public CountingScriptedRandomSource(params string[] twelveCharHexValues)
        {
            _scripts = twelveCharHexValues.Select(Convert.FromHexString).ToArray();
        }

        public int Draws => Volatile.Read(ref _draws);

        public void Fill(Span<byte> destination)
        {
            var index = Interlocked.Increment(ref _draws) - 1;
            var source = _scripts[Math.Min(index, _scripts.Length - 1)];
            source.AsSpan(0, destination.Length).CopyTo(destination);
        }
    }

    private sealed class FaultAfterFirstSaveTransactionRunner : ITransactionRunner
    {
        private readonly EfTransactionRunner _inner;
        private readonly CivicPulseDbContext _db;
        private readonly DateTime _nowUtc;

        public FaultAfterFirstSaveTransactionRunner(
            EfTransactionRunner inner,
            CivicPulseDbContext db,
            DateTime nowUtc)
        {
            _inner = inner;
            _db = db;
            _nowUtc = nowUtc;
        }

        public Task RunAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken = default) =>
            _inner.RunAsync(work, cancellationToken);

        public Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken = default) =>
            _inner.RunAsync<T>(
                async ct =>
                {
                    // Insert a complaint row inside the transaction, then trigger an unrelated MySQL error (1062 on UX_users_email).
                    _ = await work(ct);
                    _db.Users.Add(CivicPulse.Domain.Entities.User.CreateCitizen(
                        "dbo01-unrelated@example.com",
                        "Duplicate",
                        "hash",
                        _nowUtc));
                    await _db.SaveChangesAsync(ct);
                    throw new InvalidOperationException("Unreachable: duplicate email must fail.");
                },
                cancellationToken);
    }
}
