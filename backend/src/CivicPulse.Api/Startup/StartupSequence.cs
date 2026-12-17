using CivicPulse.Api.Spa;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.Infrastructure.Security;
using Microsoft.Extensions.FileProviders;

namespace CivicPulse.Api.Startup;

/// <summary>TRD §30.4 ordered start-up: secrets → options → migrate → bootstrap → demo → summary.</summary>
public static class StartupSequence
{
    private static readonly Action<ILogger, Exception?> _logDemoDeferred =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(1, nameof(StartupSequence)),
            "Demo mode is enabled; demo seed runs in a later phase.");

    private static readonly Action<ILogger, string, bool, bool, string, Exception?> _logSummary =
        LoggerMessage.Define<string, bool, bool, string>(
            LogLevel.Information,
            new EventId(2, nameof(StartupSequence)),
            "CivicPulse start-up complete. Environment={Environment} Demo={Demo} SpaTemplate={SpaTemplate} GeocoderHost={GeocoderHost}");

    public static async Task<(SpaEntryTemplate? Template, IFileProvider? Wwwroot)> RunAsync(
        WebApplication app,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);

        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("CivicPulse.Startup");
        var configuration = app.Configuration;
        var environment = app.Environment;

        SecretsStartupValidator.Validate(configuration, logger);

        var urls = app.Urls.Count > 0
            ? app.Urls.ToList()
            : configuration["urls"]?.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

        RemainingOptionsStartupValidator.Validate(
            configuration,
            environment.EnvironmentName,
            logger,
            urls);

        var template = SpaEntryTemplate.TryLoad(environment.ContentRootPath, logger);

        await StartupMigration.ApplyAsync(app.Services, environment.EnvironmentName, cancellationToken);

        var timeProvider = app.Services.GetRequiredService<TimeProvider>();
        await BootstrapAdministrator.RunAsync(app.Services, configuration, timeProvider, cancellationToken);

        var demoEnabled = string.Equals(
            configuration["Demo:Enabled"],
            "true",
            StringComparison.OrdinalIgnoreCase);
        if (demoEnabled)
        {
            _logDemoDeferred(logger, null);
        }

        _logSummary(
            logger,
            environment.EnvironmentName,
            demoEnabled,
            template is not null,
            TryHost(configuration["Geocoder:BaseUrl"]),
            null);

        IFileProvider? wwwroot = null;
        var wwwrootPath = Path.Combine(environment.ContentRootPath, "wwwroot");
        if (Directory.Exists(wwwrootPath))
        {
            wwwroot = new ExcludeIndexHtmlFileProvider(new PhysicalFileProvider(wwwrootPath));
        }

        return (template, wwwroot);
    }

    private static string TryHost(string? baseUrl)
    {
        if (Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
        {
            return uri.Host;
        }

        return "(none)";
    }
}
