using CivicPulse.Api.Spa;

namespace CivicPulse.UnitTests.Spa;

public sealed class SpaEntryTemplateTests
{
    [Fact]
    [Trait("Req", "IMP-081")]
    public void ValidTemplate_AllowsRepeatedNonce()
    {
        var html =
            """
            <html lang="__CP_LANG__" data-theme="__CP_THEME__">
            <app-root ngCspNonce="__CP_NONCE__"></app-root>
            <script nonce="__CP_NONCE__"></script>
            </html>
            """;

        Assert.Empty(SpaEntryTemplate.CollectProblems(html));
        var rendered = html
            .Replace("__CP_NONCE__", "abc", StringComparison.Ordinal)
            .Replace("__CP_LANG__", "en", StringComparison.Ordinal)
            .Replace("__CP_THEME__", "system", StringComparison.Ordinal);
        Assert.DoesNotContain("__CP_", rendered, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "IMP-081")]
    public void MissingOrRepeatedLang_Fails()
    {
        var missing =
            """
            <html data-theme="__CP_THEME__"><app-root ngCspNonce="__CP_NONCE__"></app-root></html>
            """;
        Assert.Contains(
            SpaEntryTemplate.CollectProblems(missing),
            p => p.Contains("__CP_LANG__", StringComparison.Ordinal));

        var repeated =
            """
            <html lang="__CP_LANG__" data-lang="__CP_LANG__" data-theme="__CP_THEME__">
            <app-root ngCspNonce="__CP_NONCE__"></app-root></html>
            """;
        Assert.Contains(
            SpaEntryTemplate.CollectProblems(repeated),
            p => p.Contains("__CP_LANG__", StringComparison.Ordinal));
    }
}
