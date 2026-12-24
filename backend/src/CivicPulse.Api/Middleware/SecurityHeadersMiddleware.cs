using System.Security.Cryptography;
using CivicPulse.Infrastructure.Configuration;
using CivicPulse.Api.Security;
using Microsoft.Extensions.Options;

namespace CivicPulse.Api.Middleware;

/// <summary>TRD §11.5 security headers on every response, including a fresh CSP nonce.</summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _imgSrcHosts;
    private readonly bool _includeHsts;

    public SecurityHeadersMiddleware(
        RequestDelegate next,
        IOptions<MapsOptions> maps,
        IHostEnvironment environment)
    {
        _next = next;
        ArgumentNullException.ThrowIfNull(maps);
        ArgumentNullException.ThrowIfNull(environment);

        var street = MapTileOrigin.FromTemplate(maps.Value.Street.UrlTemplate, "Maps:Street:UrlTemplate");
        var satellite = MapTileOrigin.FromTemplate(maps.Value.Satellite.UrlTemplate, "Maps:Satellite:UrlTemplate");
        _imgSrcHosts = street + " " + satellite;
        _includeHsts = !environment.IsDevelopment()
            && !string.Equals(environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var nonceBytes = RandomNumberGenerator.GetBytes(16);
        var nonce = Convert.ToBase64String(nonceBytes);
        context.Items[CspNonceItems.Key] = nonce;

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["Content-Security-Policy"] = BuildCsp(nonce, _imgSrcHosts);
            headers["X-Content-Type-Options"] = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] =
                "geolocation=(self), camera=(self), microphone=(), payment=(), usb=()";
            headers["X-Frame-Options"] = "DENY";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-origin";

            if (_includeHsts)
            {
                headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
            }

            var path = context.Request.Path.Value ?? string.Empty;
            if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
                && !headers.ContainsKey("Cache-Control"))
            {
                headers.CacheControl = "no-store";
            }

            return Task.CompletedTask;
        });

        await _next(context);
    }

    internal static string BuildCsp(string nonce, string imgSrcHosts) =>
        "default-src 'none'; "
        + "script-src 'self' 'nonce-" + nonce + "'; "
        + "style-src 'self' 'nonce-" + nonce + "'; "
        + "img-src 'self' blob: " + imgSrcHosts + "; "
        + "font-src 'self'; "
        + "connect-src 'self'; "
        + "manifest-src 'self'; "
        + "base-uri 'self'; "
        + "form-action 'self'; "
        + "frame-ancestors 'none'; "
        + "object-src 'none'";
}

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
