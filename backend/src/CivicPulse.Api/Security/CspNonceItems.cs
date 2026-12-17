namespace CivicPulse.Api.Security;

/// <summary>HttpContext.Items key for the per-response CSP nonce (TRD §11.5).</summary>
public static class CspNonceItems
{
    public const string Key = "CspNonce";
}
