using CivicPulse.Api.Security;
using CivicPulse.Domain.Enums;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace CivicPulse.Api.Spa;

/// <summary>Serves the nonce-bearing SPA entry page (TRD §11.5).</summary>
public static class SpaEntryPageEndpoint
{
    private static readonly FileExtensionContentTypeProvider _contentTypes = new();

    public static void Map(WebApplication app, SpaEntryTemplate? template, IFileProvider? wwwroot)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (template is null)
        {
            return;
        }

        // Catch-all after MapControllers: extensionless SPA routes and static assets.
        // Unknown /api paths are answered by UnknownApiNotFoundMiddleware.
        // AllowAnonymous so the fallback auth policy never blocks missing static assets (TRD §11.5).
        app.MapMethods(
                "/",
                ["GET", "HEAD"],
                (HttpContext context) => WriteEntryPage(context, template))
            .AllowAnonymous()
            .ExcludeFromDescription();

        app.MapMethods(
                "/{**path}",
                ["GET", "HEAD"],
                (HttpContext context, string? path) => HandleCatchAllAsync(context, template, wwwroot, path))
            .AllowAnonymous()
            .ExcludeFromDescription();
    }

    private static async Task HandleCatchAllAsync(
        HttpContext context,
        SpaEntryTemplate template,
        IFileProvider? wwwroot,
        string? path)
    {
        var requestPath = string.IsNullOrEmpty(path) ? "/" : "/" + path.TrimStart('/');

        if (HasFileExtension(requestPath))
        {
            await WriteAssetOrNotFoundAsync(context, wwwroot, requestPath);
            return;
        }

        await WriteEntryPage(context, template);
    }

    private static async Task WriteAssetOrNotFoundAsync(
        HttpContext context,
        IFileProvider? wwwroot,
        string requestPath)
    {
        var relativePath = requestPath.TrimStart('/');
        var file = wwwroot?.GetFileInfo(relativePath);
        if (file is null || !file.Exists || !_contentTypes.TryGetContentType(relativePath, out var contentType))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = contentType;
        context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        if (HttpMethods.IsHead(context.Request.Method))
        {
            context.Response.ContentLength = file.Length;
            return;
        }

        await context.Response.SendFileAsync(file, context.RequestAborted);
    }

    private static async Task WriteEntryPage(HttpContext context, SpaEntryTemplate template)
    {
        var nonce = context.Items[CspNonceItems.Key] as string
            ?? throw new InvalidOperationException("CSP nonce was not set by SecurityHeadersMiddleware.");

        var lang = ResolveLang(context.Request.Cookies[CookieNames.Language]);
        var theme = ResolveTheme(context.Request.Cookies[CookieNames.Theme]);
        var html = template.Render(nonce, lang, theme);

        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.Append("Vary", "Cookie");
        context.Response.Headers.Remove("ETag");
        context.Response.Headers.Remove("Last-Modified");

        if (HttpMethods.IsHead(context.Request.Method))
        {
            return;
        }

        await context.Response.WriteAsync(html, context.RequestAborted);
    }

    private static bool HasFileExtension(string path)
    {
        var lastSlash = path.LastIndexOf('/');
        var name = lastSlash >= 0 ? path[(lastSlash + 1)..] : path;
        return name.Contains('.', StringComparison.Ordinal);
    }

    private static string ResolveLang(string? raw) =>
        raw switch
        {
            "en" => LanguageLiteral.ToLiteral(Language.English),
            "hi" => LanguageLiteral.ToLiteral(Language.Hindi),
            _ => LanguageLiteral.ToLiteral(Language.English),
        };

    private static string ResolveTheme(string? raw) =>
        raw switch
        {
            "light" => ThemePreferenceLiteral.ToLiteral(ThemePreference.Light),
            "dark" => ThemePreferenceLiteral.ToLiteral(ThemePreference.Dark),
            "system" => ThemePreferenceLiteral.ToLiteral(ThemePreference.System),
            _ => ThemePreferenceLiteral.ToLiteral(ThemePreference.System),
        };
}
