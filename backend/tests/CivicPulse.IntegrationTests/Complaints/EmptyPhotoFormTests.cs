using System.Net;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;

namespace CivicPulse.IntegrationTests.Complaints;

/// <summary>
/// Records the current answer to a multipart request with no fields on the photo endpoints:
/// model binding yields no form object and the controller guard surfaces it as INTERNAL_ERROR.
/// </summary>
[Collection("civicpulse-db")]
public sealed class EmptyPhotoFormTests
{
    private readonly DatabaseFixture _fixture;

    public EmptyPhotoFormTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Submit_with_empty_form_is_answered_with_internal_error()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "empty-form-citizen@example.com");

        using var response = await PostEmptyFormAsync(citizen, "/api/v1/complaints");

        await OfficerTestSupport.AssertProblemAsync(
            response, HttpStatusCode.InternalServerError, "INTERNAL_ERROR");
    }

    [Fact]
    public async Task Resolve_with_empty_form_is_answered_with_internal_error()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Empty Form Officer", "empty-form-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "empty-form-citizen@example.com");
        await OfficerTestSupport.SignInAsync(
            officer, "empty-form-officer@example.com", OfficerTestSupport.OfficerPassword);
        var complaintId = await OfficerTestSupport.SubmitAsync(citizen, "Empty resolve form");
        await OfficerTestSupport.AssignAsync(admin, complaintId, officerId);
        await OfficerTestSupport.StartAsync(officer, complaintId);

        await OfficerTestSupport.RefreshCsrfAsync(officer);
        using var response = await PostEmptyFormAsync(officer, $"/api/v1/complaints/{complaintId}/resolve");

        await OfficerTestSupport.AssertProblemAsync(
            response, HttpStatusCode.InternalServerError, "INTERNAL_ERROR");
    }

    private static async Task<HttpResponseMessage> PostEmptyFormAsync(HttpClient client, string path)
    {
        using var form = new MultipartFormDataContent();
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = form };
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
