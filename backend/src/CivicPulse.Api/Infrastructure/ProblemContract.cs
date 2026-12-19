namespace CivicPulse.Api.Infrastructure;

/// <summary>RFC 9457 type URIs and SCR-17 titles from the TRD 8.4 catalogue.</summary>
internal static class ProblemContract
{
    public static string TypeUri(string code) => $"urn:civicpulse:error:{code}";

    public static string TitleFor(string code) => code switch
    {
        "AUTH_REQUIRED" or "INVALID_CREDENTIALS" => "Sign in required",
        "ROLE_NOT_ALLOWED" => "This page needs a different permission",
        "PAGE_NOT_FOUND" => "Page not found",
        "STATUS_CONFLICT"
            or "ASSIGN_STATUS_CONFLICT"
            or "REJECT_STATUS_CONFLICT"
            or "REPAIR_EVIDENCE_REQUIRED"
            or "OFFICER_HAS_ACTIVE_WORK"
            or "SUPPORT_INACTIVE" => "This report has changed",
        "SERVICE_UNAVAILABLE" => "Service temporarily unavailable",
        "INTERNAL_ERROR" => "Something needs our attention",
        _ => "We could not complete that action",
    };
}
