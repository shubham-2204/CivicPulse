using CivicPulse.Api.Infrastructure;
using CivicPulse.Api.Middleware;
using CivicPulse.Api.Security;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Spa;

/// <summary>Serves the nonce-bearing SPA entry page (TRD §11.5).</summary>
public static class SpaEntryPageEndpoint
{
    public static void Map(WebApplication app, SpaEntryTemplate? template)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (template is null)
        {
            return;
        }

        // Catch-all after MapControllers: extensionless SPA routes, extension 404s, unknown /api JSON 404.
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
                (HttpContext context, string? path) => HandleCatchAllAsync(context, template, path))
            .AllowAnonymous()
            .ExcludeFromDescription();
    }

    private static async Task HandleCatchAllAsync(
        HttpContext context,
        SpaEntryTemplate template,
        string? path)
    {
        var requestPath = string.IsNullOrEmpty(path) ? "/" : "/" + path.TrimStart('/');

        if (requestPath.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
        {
            await WriteApiNotFoundAsync(context);
            return;
        }

        if (HasFileExtension(requestPath))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await WriteEntryPage(context, template);
    }

    private static async Task WriteApiNotFoundAsync(HttpContext context)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.ItemKey] as string
            ?? context.TraceIdentifier;
        var entry = ErrorCodes.PageNotFound;
        var problem = new ProblemDetails
        {
            Type = ProblemContract.TypeUri(entry.Code.Value),
            Title = ProblemContract.TitleFor(entry.Code.Value),
            Status = StatusCodes.Status404NotFound,
            Detail = entry.EnglishDetail,
            Instance = context.Request.Path,
        };
        problem.Extensions["code"] = entry.Code;
        problem.Extensions["traceId"] = correlationId;

        context.Response.StatusCode = StatusCodes.Status404NotFound;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem, context.RequestAborted);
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
