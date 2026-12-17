using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CivicPulse.IntegrationTests.Security;

[Collection("civicpulse-db")]
public sealed class SpaEntryPageTests
{
    private readonly DatabaseFixture _fixture;

    public SpaEntryPageTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-081")]
    [Trait("Req", "IMP-084")]
    public async Task EntryPage_HeaderNonceMatchesBody_AndIsNotCached()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        var root = CreateContentRootWithTemplate(
            """
            <html lang="__CP_LANG__" data-theme="__CP_THEME__">
            <app-root ngCspNonce="__CP_NONCE__"></app-root>
            <script nonce="__CP_NONCE__"></script>
            </html>
            """);

        try
        {
            await using var factory = new SpaApiFactory(_fixture.ConnectionString, _fixture.TimeProvider, root);
            using var client = factory.CreateClient(
                new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

            using var response = await client.GetAsync("/officer/dashboard", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/html; charset=utf-8", response.Content.Headers.ContentType?.ToString());
            Assert.Contains("no-store", response.Headers.CacheControl?.ToString() ?? "", StringComparison.Ordinal);
            Assert.Contains(response.Headers.Vary, v => v.Contains("Cookie", StringComparison.OrdinalIgnoreCase));
            Assert.False(response.Headers.ETag is not null);
            Assert.False(response.Content.Headers.LastModified is not null);

            var csp = response.Headers.GetValues("Content-Security-Policy").Single();
            var headerNonce = Regex.Match(csp, @"'nonce-([^']+)'").Groups[1].Value;
            Assert.False(string.IsNullOrWhiteSpace(headerNonce));

            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.DoesNotContain("__CP_", body, StringComparison.Ordinal);
            Assert.Contains($"ngCspNonce=\"{headerNonce}\"", body, StringComparison.Ordinal);
            Assert.Equal(2, Regex.Count(body, Regex.Escape(headerNonce)));

            using var second = await client.GetAsync("/", TestContext.Current.CancellationToken);
            var csp2 = second.Headers.GetValues("Content-Security-Policy").Single();
            var nonce2 = Regex.Match(csp2, @"'nonce-([^']+)'").Groups[1].Value;
            Assert.NotEqual(headerNonce, nonce2);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    [Trait("Req", "IMP-081")]
    public async Task MissingAssetWithExtension_ReturnsEmpty404_NotHtml()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        var root = CreateContentRootWithTemplate(
            """
            <html lang="__CP_LANG__" data-theme="__CP_THEME__">
            <app-root ngCspNonce="__CP_NONCE__"></app-root>
            </html>
            """);

        try
        {
            await using var factory = new SpaApiFactory(_fixture.ConnectionString, _fixture.TimeProvider, root);
            using var client = factory.CreateClient();
            using var response = await client.GetAsync("/missing.js", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.DoesNotContain("<html", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    [Trait("Req", "IMP-081")]
    public void MalformedTemplate_RefusesAtStartup()
    {
        var root = CreateContentRootWithTemplate(
            """
            <html lang="__CP_LANG__" data-theme="__CP_THEME__">
            <app-root></app-root>
            </html>
            """);

        try
        {
            var factory = new SpaApiFactory(_fixture.ConnectionString, _fixture.TimeProvider, root);
            var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
            Assert.Contains("__CP_NONCE__", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateContentRootWithTemplate(string html)
    {
        var root = Path.Combine(Path.GetTempPath(), "civicpulse-spa-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "wwwroot"));
        File.WriteAllText(Path.Combine(root, "wwwroot", "index.html"), html);
        File.WriteAllText(Path.Combine(root, "appsettings.json"), "{}");
        return root;
    }

    private sealed class SpaApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;
        private readonly FakeTimeProvider _timeProvider;
        private readonly string _contentRoot;

        public SpaApiFactory(string connectionString, FakeTimeProvider timeProvider, string contentRoot)
        {
            _connectionString = connectionString;
            _timeProvider = timeProvider;
            _contentRoot = contentRoot;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseContentRoot(_contentRoot);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Default"] = _connectionString,
                        ["Security:FingerprintKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                        ["Security:SessionSigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                        ["Security:SessionMinutes"] = "30",
                        ["Security:CookieSecure"] = "false",
                        ["Geocoder:BaseUrl"] = "https://photon.komoot.io",
                        ["Maps:Street:UrlTemplate"] = "https://tile.openstreetmap.org/{z}/{x}/{y}.png",
                        ["Maps:Satellite:UrlTemplate"] =
                            "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}",
                    });
            });

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(_timeProvider);
            });
        }
    }
}
