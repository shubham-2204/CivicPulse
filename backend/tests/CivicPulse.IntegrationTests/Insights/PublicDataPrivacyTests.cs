using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;

namespace CivicPulse.IntegrationTests.Insights;

[Collection("civicpulse-db")]
public sealed class PublicDataPrivacyTests
{
    private readonly DatabaseFixture _fixture;

    public PublicDataPrivacyTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-165")]
    [Trait("Req", "BR-ANO-02")]
    [Trait("Req", "NFR-SEC-08")]
    public async Task Community_tracking_statistics_and_csv_never_expose_private_identity()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var owner = factory.CreateClient(new() { HandleCookies = true });
        using var supporter = factory.CreateClient(new() { HandleCookies = true });
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var visitor = factory.CreateClient();

        const string ownerEmail = "privacy-owner@example.com";
        const string supporterEmail = "privacy-supporter@example.com";
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(owner, ownerEmail);
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(supporter, supporterEmail);
        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);

        await OfficerTestSupport.RefreshCsrfAsync(owner);
        using (var profile = await owner.PutAsJsonAsync(
                   "/api/v1/profile",
                   new
                   {
                       displayName = "Privacy Owner",
                       language = "en",
                       theme = "system",
                       phone = "+91 98765 43210",
                       homeLatitude = 26.9124,
                       homeLongitude = 75.7873,
                   },
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        }

        var namedId = await OfficerTestSupport.SubmitAsync(owner, "Named privacy pothole");
        var anonymousId = await OfficerTestSupport.SubmitAsync(
            owner, "Anonymous privacy pothole", anonymous: true);
        await OfficerTestSupport.RefreshCsrfAsync(supporter);
        using (var support = await supporter.PostAsync(
                   $"/api/v1/community/issues/{namedId}/support",
                   content: null,
                   TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.OK, support.StatusCode);
        }

        var namedReference = await ReadReferenceAsync(owner, namedId);
        var anonymousReference = await ReadReferenceAsync(owner, anonymousId);

        using var staffDetail = await admin.GetAsync(
            $"/api/v1/complaints/{anonymousId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, staffDetail.StatusCode);
        var staffJson = await staffDetail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using (var staffDoc = JsonDocument.Parse(staffJson))
        {
            Assert.Equal("ANONYMOUS", staffDoc.RootElement.GetProperty("reportedBy").GetString());
        }

        AssertNoPrivateIdentity(staffJson, ownerEmail, supporterEmail);

        using var map = await supporter.GetAsync(
            "/api/v1/community/map", TestContext.Current.CancellationToken);
        using var feed = await supporter.GetAsync(
            "/api/v1/community/feed", TestContext.Current.CancellationToken);
        using var summary = await supporter.GetAsync(
            $"/api/v1/community/issues/{namedId}", TestContext.Current.CancellationToken);
        using var tracking = await visitor.GetAsync(
            $"/api/v1/public/tracking/{namedReference}", TestContext.Current.CancellationToken);
        using var anonymousTracking = await visitor.GetAsync(
            $"/api/v1/public/tracking/{anonymousReference}", TestContext.Current.CancellationToken);
        using var statistics = await visitor.GetAsync(
            "/api/v1/public/statistics", TestContext.Current.CancellationToken);
        using var csv = await admin.GetAsync(
            "/api/v1/exports/complaints.csv", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, map.StatusCode);
        Assert.Equal(HttpStatusCode.OK, feed.StatusCode);
        Assert.Equal(HttpStatusCode.OK, summary.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tracking.StatusCode);
        Assert.Equal(HttpStatusCode.OK, anonymousTracking.StatusCode);
        Assert.Equal(HttpStatusCode.OK, statistics.StatusCode);
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);

        foreach (var response in new[] { map, feed, summary, tracking, anonymousTracking, statistics, csv })
        {
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            AssertNoPrivateIdentity(body, ownerEmail, supporterEmail);
        }
    }

    private static void AssertNoPrivateIdentity(string body, string ownerEmail, string supporterEmail)
    {
        Assert.DoesNotContain(ownerEmail, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(supporterEmail, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Privacy Owner", body, StringComparison.Ordinal);
        Assert.DoesNotContain("98765 43210", body, StringComparison.Ordinal);
        Assert.DoesNotContain("+91 98765 43210", body, StringComparison.Ordinal);
        Assert.DoesNotContain("fingerprint", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("homeLatitude", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("homeLongitude", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("reporterId", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("supporterId", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(OfficerTestSupport.AdminEmail, body, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> ReadReferenceAsync(HttpClient client, long id)
    {
        using var detail = await client.GetAsync(
            $"/api/v1/complaints/{id}", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(
            await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return doc.RootElement.GetProperty("reference").GetString()!;
    }
}
