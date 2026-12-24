using System.Text.Json;
using CivicPulse.IntegrationTests.Infrastructure;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CivicPulse.IntegrationTests.Api;

/// <summary>
/// Unmapped API paths return PAGE_NOT_FOUND for every method, with or without the SPA entry page.
/// A known path with an unsupported verb keeps its previous 401 or 405 answer.
/// </summary>
[Collection("civicpulse-db")]
public sealed class UnknownApiRouteTests
{
    private const string EntryPage =
        """
        <html lang="__CP_LANG__" data-theme="__CP_THEME__">
        <app-root ngCspNonce="__CP_NONCE__"></app-root>
        </html>
        """;

    private const string UnknownPath = "/api/v1/no-such-endpoint";
    private const string GetOnlyPath = "/api/v1/health";
    private const string Problem = "application/problem+json";
    private const string AuthRequiredCodeJson = "\"AUTH_REQUIRED\"";
    private const string PageNotFoundCodeJson = "\"PAGE_NOT_FOUND\"";

    private readonly DatabaseFixture _fixture;

    public UnknownApiRouteTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    public static TheoryData<bool, string, string, int, string?, string?> AnonymousCases => new()
    {
        { true, "GET", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { true, "HEAD", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { true, "POST", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { true, "DELETE", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { true, "DELETE", GetOnlyPath, 401, Problem, AuthRequiredCodeJson },
        { false, "GET", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { false, "HEAD", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { false, "POST", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { false, "DELETE", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { false, "DELETE", GetOnlyPath, 401, Problem, AuthRequiredCodeJson },
    };

    public static TheoryData<bool, string, string, int, string?, string?> SignedInCases => new()
    {
        { true, "GET", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { true, "HEAD", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { true, "POST", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { true, "DELETE", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { true, "DELETE", GetOnlyPath, 405, null, null },
        { false, "GET", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { false, "HEAD", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { false, "POST", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { false, "DELETE", UnknownPath, 404, Problem, PageNotFoundCodeJson },
        { false, "DELETE", GetOnlyPath, 405, null, null },
    };

    [Theory]
    [MemberData(nameof(AnonymousCases))]
    public Task Unknown_api_request_from_anonymous_caller_keeps_its_current_answer(
        bool hasEntryPage, string method, string path, int status, string? mediaType, string? codeJson)
        => AssertAnswerAsync(hasEntryPage, signedIn: false, method, path, status, mediaType, codeJson);

    [Theory]
    [MemberData(nameof(SignedInCases))]
    public Task Unknown_api_request_from_signed_in_caller_keeps_its_current_answer(
        bool hasEntryPage, string method, string path, int status, string? mediaType, string? codeJson)
        => AssertAnswerAsync(hasEntryPage, signedIn: true, method, path, status, mediaType, codeJson);

    private async Task AssertAnswerAsync(
        bool hasEntryPage,
        bool signedIn,
        string method,
        string path,
        int expectedStatus,
        string? expectedMediaType,
        string? expectedCodeJson)
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        var root = ContentRootApiFactory.CreateContentRoot(hasEntryPage ? EntryPage : null);
        try
        {
            await using var factory = new ContentRootApiFactory(_fixture.ConnectionString, _fixture.TimeProvider, root);
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
            if (signedIn)
            {
                await OfficerTestSupport.RegisterAndSignInCitizenAsync(client, "route-citizen@example.com");
            }

            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            Assert.True(
                expectedStatus == (int)response.StatusCode,
                $"{method} {path}: expected {expectedStatus}, got {(int)response.StatusCode} {body}");
            Assert.Equal(expectedMediaType, response.Content.Headers.ContentType?.MediaType);
            if (expectedCodeJson is null)
            {
                Assert.Equal(string.Empty, body);
                return;
            }

            using var problem = JsonDocument.Parse(body);
            Assert.Equal(expectedCodeJson, problem.RootElement.GetProperty("code").GetRawText());
            Assert.Equal(expectedStatus, problem.RootElement.GetProperty("status").GetInt32());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
