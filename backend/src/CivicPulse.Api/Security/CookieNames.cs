namespace CivicPulse.Api.Security;

/// <summary>Authoritative cookie names (TRD §11.1).</summary>
public static class CookieNames
{
    public const string Session = "cp_session";
    public const string Antiforgery = "cp_af";
    public const string XsrfToken = "XSRF-TOKEN";
    public const string Language = "cp_lang";
    public const string Theme = "cp_theme";
}
