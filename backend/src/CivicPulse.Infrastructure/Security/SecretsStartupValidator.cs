using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CivicPulse.Infrastructure.Security;

/// <summary>
/// TRD §12.3 / §30.4 step 1: refuse to start when session or fingerprint secrets are missing or weak.
/// Messages name the setting only — never the value, prefix, length or hash.
/// </summary>
public static class SecretsStartupValidator
{
    private static readonly string[] _placeholderWords =
    [
        "changeme",
        "change-me",
        "placeholder",
        "replace",
        "example",
        "sample",
        "secret",
        "default",
        "test",
    ];

    private static readonly Action<ILogger, string, Exception?> _logCritical =
        LoggerMessage.Define<string>(
            LogLevel.Critical,
            new EventId(1, nameof(SecretsStartupValidator)),
            "Secrets start-up validation failed: {Problems}");

    public static void Validate(IConfiguration configuration, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);

        var problems = CollectProblems(configuration);
        if (problems.Count == 0)
        {
            return;
        }

        var joined = string.Join(' ', problems);
        _logCritical(logger, joined, null);
        throw new InvalidOperationException(joined);
    }

    public static IReadOnlyList<string> CollectProblems(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var problems = new List<string>();
        var fingerprint = configuration["Security:FingerprintKey"];
        var session = configuration["Security:SessionSigningKey"];

        Evaluate("Security:FingerprintKey", fingerprint, problems);
        Evaluate("Security:SessionSigningKey", session, problems);

        if (!string.IsNullOrWhiteSpace(fingerprint)
            && !string.IsNullOrWhiteSpace(session)
            && KeysEqual(fingerprint, session))
        {
            problems.Add(
                "Configuration setting 'Security:FingerprintKey' is missing or too weak. See README section \"Secrets\".");
            problems.Add(
                "Configuration setting 'Security:SessionSigningKey' is missing or too weak. See README section \"Secrets\".");
        }

        return problems;
    }

    private static void Evaluate(string settingName, string? encoded, List<string> problems)
    {
        var failure = FailureMessage(settingName);

        if (string.IsNullOrWhiteSpace(encoded))
        {
            problems.Add(failure);
            return;
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(encoded);
        }
        catch (FormatException)
        {
            problems.Add(failure);
            return;
        }

        if (bytes.Length < 32)
        {
            problems.Add(failure);
            return;
        }

        if (bytes.Distinct().Count() < 12)
        {
            problems.Add(failure);
            return;
        }

        if (IsPrintablePlaceholder(bytes))
        {
            problems.Add(failure);
        }
    }

    private static bool KeysEqual(string left, string right)
    {
        if (string.Equals(left, right, StringComparison.Ordinal))
        {
            return true;
        }

        try
        {
            var leftBytes = Convert.FromBase64String(left);
            var rightBytes = Convert.FromBase64String(right);
            return leftBytes.AsSpan().SequenceEqual(rightBytes);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsPrintablePlaceholder(byte[] bytes)
    {
        foreach (var value in bytes)
        {
            if (value is < 32 or > 126)
            {
                return false;
            }
        }

        var text = Encoding.ASCII.GetString(bytes);
        foreach (var word in _placeholderWords)
        {
            if (text.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string FailureMessage(string settingName) =>
        $"Configuration setting '{settingName}' is missing or too weak. See README section \"Secrets\".";
}
