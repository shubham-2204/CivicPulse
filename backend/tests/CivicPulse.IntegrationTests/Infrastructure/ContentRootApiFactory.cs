using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CivicPulse.IntegrationTests.Infrastructure;

/// <summary>
/// API host whose content root is a temporary folder, so a test decides whether
/// <c>wwwroot/index.html</c> exists instead of depending on the local build output.
/// </summary>
internal sealed class ContentRootApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly FakeTimeProvider _timeProvider;
    private readonly string _contentRoot;

    public ContentRootApiFactory(string connectionString, FakeTimeProvider timeProvider, string contentRoot)
    {
        _connectionString = connectionString;
        _timeProvider = timeProvider;
        _contentRoot = contentRoot;
    }

    /// <summary>Creates a content root with an empty <c>appsettings.json</c> and, optionally, an entry page.</summary>
    public static string CreateContentRoot(string? entryPageHtml)
    {
        var root = Path.Combine(Path.GetTempPath(), "civicpulse-spa-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "appsettings.json"), "{}");
        if (entryPageHtml is not null)
        {
            Directory.CreateDirectory(Path.Combine(root, "wwwroot"));
            File.WriteAllText(Path.Combine(root, "wwwroot", "index.html"), entryPageHtml);
        }

        return root;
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
