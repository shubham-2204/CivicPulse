using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace CivicPulse.IntegrationTests.Infrastructure;

/// <summary>
/// Sign-in, CSRF and multipart helpers (IMP-063). Extended as endpoints appear in later phases.
/// </summary>
public static class ApiTestHelpers
{
    public static Task<HttpResponseMessage> SignInAsync(
        HttpClient client,
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        // API-04 arrives in Phase 3; keep the contract stable for callers.
        return client.PostAsJsonAsync(
            "/api/v1/auth/sign-in",
            new { email, password },
            cancellationToken);
    }

    public static async Task<string?> ReadCsrfTokenAsync(
        HttpClient client,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        // API-02 issues XSRF-TOKEN; until then callers get null.
        using var response = await client.GetAsync("/api/v1/session", cancellationToken);
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return null;
        }

        foreach (var cookie in cookies)
        {
            const string prefix = "XSRF-TOKEN=";
            var start = cookie.IndexOf(prefix, StringComparison.Ordinal);
            if (start < 0)
            {
                continue;
            }

            var valueStart = start + prefix.Length;
            var valueEnd = cookie.IndexOf(';', valueStart);
            return valueEnd < 0
                ? cookie[valueStart..]
                : cookie[valueStart..valueEnd];
        }

        return null;
    }

    public static MultipartFormDataContent CreatePhotographMultipart(
        string fieldName,
        string fileName,
        string contentType,
        byte[] bytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(bytes);

        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(file, fieldName, fileName);
        return content;
    }
}
