namespace CivicPulse.Application.Security;

/// <summary>Same-site relative path guard for preference redirects (TRD §11.6, NFR-SEC-12).</summary>
public static class SafePath
{
    public const int MaxLength = 200;
    public const string Default = "/";

    public static string Resolve(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return Default;
        }

        var path = candidate.Trim();
        if (path.Length > MaxLength)
        {
            return Default;
        }

        if (!path.StartsWith('/') || path.StartsWith("//", StringComparison.Ordinal))
        {
            return Default;
        }

        if (path.AsSpan().IndexOfAny(['\\', ':']) >= 0 || path.Any(char.IsControl))
        {
            return Default;
        }

        return path;
    }
}
