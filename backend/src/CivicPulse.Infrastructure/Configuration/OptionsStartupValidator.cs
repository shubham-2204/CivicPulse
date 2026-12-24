using CivicPulse.Application.Validation;
using CivicPulse.Infrastructure.Locations;
using CivicPulse.Infrastructure.Seeding;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CivicPulse.Infrastructure.Configuration;

/// <summary>
/// TRD §30.4 step 2: non-secret options (admin pair shape, maps, geocoder, demo, locations).
/// Messages name settings only — never values.
/// </summary>
public sealed class OptionsStartupValidator :
    IValidateOptions<SecurityOptions>,
    IValidateOptions<DemoOptions>
{
    private readonly string _environmentName;

    public OptionsStartupValidator(string environmentName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(environmentName);
        _environmentName = environmentName;
    }

    private static readonly string[] _adminPasswordPlaceholders =
    [
        "changeme",
        "change-me",
        "replaceme",
        "replace-me",
        "placeholder",
        "yourpassword",
        "your-password",
    ];

    private static readonly Action<ILogger, string, Exception?> _logCritical =
        LoggerMessage.Define<string>(
            LogLevel.Critical,
            new EventId(1, nameof(OptionsStartupValidator)),
            "Options start-up validation failed: {Problems}");

    public ValidateOptionsResult Validate(string? name, SecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.SessionMinutes is < 1 or > 480)
        {
            return ValidateOptionsResult.Fail("Security:SessionMinutes must be between 1 and 480.");
        }

        var isDevOrTest = IsDevelopment(_environmentName) || IsTesting(_environmentName);

        if (options.SessionMinutes != 30 && !isDevOrTest)
        {
            return ValidateOptionsResult.Fail(
                "Security:SessionMinutes may differ from 30 only in Development or Testing.");
        }

        if (!options.CookieSecure && !isDevOrTest)
        {
            return ValidateOptionsResult.Fail(
                "Security:CookieSecure may be false only in Development or Testing.");
        }

        return ValidateOptionsResult.Success;
    }

    public ValidateOptionsResult Validate(string? name, DemoOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Enabled && !IsDevelopment(_environmentName))
        {
            return ValidateOptionsResult.Fail("Demo:Enabled may be true only in Development.");
        }

        return ValidateOptionsResult.Success;
    }

    public static void Validate(
        IConfiguration configuration,
        string environmentName,
        ILogger logger,
        IReadOnlyList<string>? applicationUrls = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(environmentName);
        ArgumentNullException.ThrowIfNull(logger);

        var problems = CollectProblems(configuration, environmentName, applicationUrls);
        if (problems.Count == 0)
        {
            return;
        }

        var joined = string.Join(' ', problems);
        _logCritical(logger, joined, null);
        throw new InvalidOperationException(joined);
    }

    public static IReadOnlyList<string> CollectProblems(
        IConfiguration configuration,
        string environmentName,
        IReadOnlyList<string>? applicationUrls = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(environmentName);

        var problems = new List<string>();
        CollectAdminProblems(configuration, problems);
        CollectGeocoderProblems(configuration, problems);
        CollectMapsProblems(configuration, problems);
        CollectLocationsProblems(configuration, problems);
        CollectDemoProblems(configuration, environmentName, applicationUrls, problems);
        CollectSecurityProblems(configuration, environmentName, problems);
        return problems;
    }

    public static bool IsAdminPasswordPlaceholder(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        var trimmed = password.Trim();
        if (string.Equals(trimmed, DemoCredentials.Password, StringComparison.Ordinal))
        {
            return true;
        }

        var lower = trimmed.ToLowerInvariant();
        foreach (var fragment in _adminPasswordPlaceholders)
        {
            if (lower.Contains(fragment, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsValidAdminEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 190)
        {
            return false;
        }

        return EmailFormat.IsValid(email.Trim());
    }

    private static void CollectAdminProblems(IConfiguration configuration, List<string> problems)
    {
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        var emailSet = !string.IsNullOrWhiteSpace(email);
        var passwordSet = !string.IsNullOrWhiteSpace(password);

        if (!emailSet && !passwordSet)
        {
            return;
        }

        if (emailSet != passwordSet)
        {
            problems.Add(
                emailSet
                    ? "Configuration setting 'Admin:Password' is missing."
                    : "Configuration setting 'Admin:Email' is missing.");
            return;
        }

        if (!IsValidAdminEmail(email))
        {
            problems.Add("Configuration setting 'Admin:Email' is missing or invalid.");
        }

        if (!PasswordRule.IsValid(password))
        {
            problems.Add("Configuration setting 'Admin:Password' does not meet the password rule.");
        }
        else if (IsAdminPasswordPlaceholder(password))
        {
            problems.Add("Configuration setting 'Admin:Password' is a placeholder value.");
        }
    }

    private static void CollectGeocoderProblems(IConfiguration configuration, List<string> problems)
    {
        var baseUrl = configuration["Geocoder:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl)
            || !Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
        {
            problems.Add("Configuration setting 'Geocoder:BaseUrl' is missing or invalid.");
            return;
        }

        var isHttps = string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        var isLocalHttp = string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            && IsLoopbackHost(uri.Host);

        if (!isHttps && !isLocalHttp)
        {
            problems.Add("Configuration setting 'Geocoder:BaseUrl' is missing or invalid.");
        }
    }

    private static void CollectMapsProblems(IConfiguration configuration, List<string> problems)
    {
        ValidateMapTemplate(configuration["Maps:Street:UrlTemplate"], "Maps:Street:UrlTemplate", problems);
        ValidateMapTemplate(configuration["Maps:Satellite:UrlTemplate"], "Maps:Satellite:UrlTemplate", problems);
    }

    private static void ValidateMapTemplate(string? template, string settingName, List<string> problems)
    {
        if (string.IsNullOrWhiteSpace(template)
            || !template.Contains("{z}", StringComparison.Ordinal)
            || !template.Contains("{x}", StringComparison.Ordinal)
            || !template.Contains("{y}", StringComparison.Ordinal))
        {
            problems.Add($"Configuration setting '{settingName}' is missing or invalid.");
            return;
        }

        var prefix = template;
        var brace = template.IndexOf('{', StringComparison.Ordinal);
        if (brace >= 0)
        {
            prefix = template[..brace];
        }

        if (!Uri.TryCreate(prefix, UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"Configuration setting '{settingName}' is missing or invalid.");
        }
    }

    private static void CollectLocationsProblems(IConfiguration configuration, List<string> problems)
    {
        var filePath = configuration["Locations:FilePath"];
        if (string.IsNullOrWhiteSpace(filePath))
        {
            // Development without a gazetteer: every pin resolves to OTHER.
            return;
        }

        var document = JsonGazetteer.Read(GazetteerFilePath.Resolve(filePath));
        if (document is null)
        {
            problems.Add("Configuration setting 'Locations:FilePath' is missing or invalid.");
            return;
        }

        if (!GazetteerValidator.TryValidate(document, out var reason))
        {
            problems.Add(
                "Configuration setting 'Locations:FilePath' is missing or invalid."
                + (reason is null ? string.Empty : " " + reason));
        }
    }

    private static void CollectDemoProblems(
        IConfiguration configuration,
        string environmentName,
        IReadOnlyList<string>? applicationUrls,
        List<string> problems)
    {
        if (!ReadBoolean(configuration["Demo:Enabled"], "Demo:Enabled", problems))
        {
            return;
        }

        if (!IsDevelopment(environmentName))
        {
            problems.Add("Configuration setting 'Demo:Enabled' may be true only in Development.");
            return;
        }

        var urls = ResolveBindingUrls(configuration, applicationUrls);
        if (urls.Count == 0)
        {
            return;
        }

        foreach (var url in urls)
        {
            if (!TryGetHost(url, out var host) || !IsLoopbackHost(host))
            {
                problems.Add(
                    "Configuration setting 'Demo:Enabled' requires loopback-only bindings.");
                return;
            }
        }
    }

    private static List<string> ResolveBindingUrls(
        IConfiguration configuration,
        IReadOnlyList<string>? applicationUrls)
    {
        var urls = new List<string>();
        if (applicationUrls is not null)
        {
            urls.AddRange(applicationUrls);
        }

        var configured = configuration["urls"]
            ?? configuration["ASPNETCORE_URLS"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            urls.AddRange(
                configured.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        foreach (var endpoint in configuration.GetSection("Kestrel:Endpoints").GetChildren())
        {
            var url = endpoint["Url"];
            if (!string.IsNullOrWhiteSpace(url))
            {
                urls.Add(url);
            }
        }

        return urls;
    }

    private static bool TryGetHost(string url, out string host)
    {
        host = string.Empty;
        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute))
        {
            host = absolute.Host;
            return true;
        }

        // Kestrel forms such as http://*:5080 or http://0.0.0.0:5080
        if (Uri.TryCreate(url.Replace("*", "0.0.0.0", StringComparison.Ordinal), UriKind.Absolute, out var wildcard))
        {
            host = wildcard.Host;
            return true;
        }

        return false;
    }

    private static void CollectSecurityProblems(
        IConfiguration configuration,
        string environmentName,
        List<string> problems)
    {
        var sessionMinutes = ReadInt(configuration["Security:SessionMinutes"], "Security:SessionMinutes", problems, 30);
        if (sessionMinutes is < 1 or > 480)
        {
            problems.Add("Configuration setting 'Security:SessionMinutes' must be between 1 and 480.");
        }

        var isDevOrTest = IsDevelopment(environmentName) || IsTesting(environmentName);

        if (sessionMinutes != 30 && !isDevOrTest)
        {
            problems.Add(
                "Configuration setting 'Security:SessionMinutes' may differ from 30 only in Development or Testing.");
        }

        var cookieSecure = ReadBoolean(
            configuration["Security:CookieSecure"],
            "Security:CookieSecure",
            problems,
            defaultValue: true);
        if (!cookieSecure && !isDevOrTest)
        {
            problems.Add(
                "Configuration setting 'Security:CookieSecure' may be false only in Development or Testing.");
        }
    }

    private static bool ReadBoolean(
        string? raw,
        string settingName,
        List<string> problems,
        bool defaultValue = false)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        if (bool.TryParse(raw, out var value))
        {
            return value;
        }

        problems.Add($"Configuration setting '{settingName}' is missing or invalid.");
        return defaultValue;
    }

    private static int ReadInt(string? raw, string settingName, List<string> problems, int defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        if (int.TryParse(
                raw,
                System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture,
                out var value))
        {
            return value;
        }

        problems.Add($"Configuration setting '{settingName}' is missing or invalid.");
        return defaultValue;
    }

    private static bool IsDevelopment(string environmentName) =>
        string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase);

    private static bool IsTesting(string environmentName) =>
        string.Equals(environmentName, "Testing", StringComparison.OrdinalIgnoreCase);

    private static bool IsLoopbackHost(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
        || string.Equals(host, "::1", StringComparison.OrdinalIgnoreCase)
        || string.Equals(host, "[::1]", StringComparison.OrdinalIgnoreCase);
}
