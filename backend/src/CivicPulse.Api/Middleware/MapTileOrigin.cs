namespace CivicPulse.Api.Middleware;

/// <summary>Derives HTTPS origins for CSP img-src from map URL templates.</summary>
public static class MapTileOrigin
{
    public static string FromTemplate(string urlTemplate, string settingName)
    {
        if (string.IsNullOrWhiteSpace(urlTemplate))
        {
            throw new InvalidOperationException(
                $"Configuration setting '{settingName}' is missing or invalid.");
        }

        var prefix = urlTemplate;
        var brace = urlTemplate.IndexOf('{', StringComparison.Ordinal);
        if (brace >= 0)
        {
            prefix = urlTemplate[..brace];
        }

        if (!Uri.TryCreate(prefix, UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Configuration setting '{settingName}' is missing or invalid.");
        }

        return uri.GetLeftPart(UriPartial.Authority);
    }
}
