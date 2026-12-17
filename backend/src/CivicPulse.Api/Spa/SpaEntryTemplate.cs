using System.Text.RegularExpressions;

namespace CivicPulse.Api.Spa;

/// <summary>
/// In-memory SPA index.html template with token rules (TRD §11.5, S-09 dispositions).
/// </summary>
public sealed partial class SpaEntryTemplate
{
    public const string NonceToken = "__CP_NONCE__";
    public const string LangToken = "__CP_LANG__";
    public const string ThemeToken = "__CP_THEME__";

    private static readonly Action<ILogger, Exception?> _logMissingTemplate =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1, nameof(SpaEntryTemplate)),
            "SPA entry template wwwroot/index.html was not found; serving API only.");

    private readonly string _template;

    private SpaEntryTemplate(string template)
    {
        _template = template;
    }

    public static SpaEntryTemplate? TryLoad(string contentRootPath, ILogger logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRootPath);
        ArgumentNullException.ThrowIfNull(logger);

        var path = Path.Combine(contentRootPath, "wwwroot", "index.html");
        if (!File.Exists(path))
        {
            _logMissingTemplate(logger, null);
            return null;
        }

        var text = File.ReadAllText(path);
        var problems = CollectProblems(text);
        if (problems.Count > 0)
        {
            throw new InvalidOperationException(string.Join(' ', problems));
        }

        return new SpaEntryTemplate(text);
    }

    public static IReadOnlyList<string> CollectProblems(string template)
    {
        var problems = new List<string>();

        var nonceCount = CountOccurrences(template, NonceToken);
        var langCount = CountOccurrences(template, LangToken);
        var themeCount = CountOccurrences(template, ThemeToken);

        if (nonceCount < 1)
        {
            problems.Add("SPA entry template is missing __CP_NONCE__.");
        }

        if (langCount != 1)
        {
            problems.Add("SPA entry template must contain __CP_LANG__ exactly once.");
        }

        if (themeCount != 1)
        {
            problems.Add("SPA entry template must contain __CP_THEME__ exactly once.");
        }

        if (problems.Count == 0)
        {
            var dryRun = Substitute(template, "dGVzdA==", "en", "system");
            if (RemainingTokenRegex().IsMatch(dryRun))
            {
                problems.Add("SPA entry template dry-run left unsubstituted __CP_* tokens.");
            }
        }

        return problems;
    }

    public string Render(string nonce, string lang, string theme) =>
        Substitute(_template, nonce, lang, theme);

    private static string Substitute(string template, string nonce, string lang, string theme)
    {
        var result = template.Replace(NonceToken, nonce, StringComparison.Ordinal);
        result = result.Replace(LangToken, lang, StringComparison.Ordinal);
        result = result.Replace(ThemeToken, theme, StringComparison.Ordinal);
        return result;
    }

    private static int CountOccurrences(string haystack, string needle)
    {
        var count = 0;
        var index = 0;
        while ((index = haystack.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += needle.Length;
        }

        return count;
    }

    [GeneratedRegex(@"__CP_[A-Z0-9_]+__", RegexOptions.CultureInvariant)]
    private static partial Regex RemainingTokenRegex();
}
