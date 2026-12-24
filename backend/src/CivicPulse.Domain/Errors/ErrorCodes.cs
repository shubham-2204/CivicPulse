namespace CivicPulse.Domain.Errors;

/// <summary>
/// Single source for every TRD 8.4 catalogue row: code, default English detail, and error class (TRD 6.3).
/// Hindi translations live in the SPA (IMP-087). Field-level codes are not catalogue rows.
/// </summary>
public static class ErrorCodes
{
    public static ErrorEntry AuthRequired { get; } = new(
        "AUTH_REQUIRED",
        "Your session has expired. Please sign in again.",
        ErrorClass.Unauthenticated);

    public static ErrorEntry InvalidCredentials { get; } = new(
        "INVALID_CREDENTIALS",
        "Email or password is incorrect.",
        ErrorClass.Unauthenticated);

    public static ErrorEntry RoleNotAllowed { get; } = new(
        "ROLE_NOT_ALLOWED",
        "Use the workspace assigned to your account.",
        ErrorClass.Forbidden);

    public static ErrorEntry ReportNotAvailable { get; } = new(
        "REPORT_NOT_AVAILABLE",
        "This report is not available to your account.",
        ErrorClass.Forbidden);

    public static ErrorEntry CsrfInvalid { get; } = new(
        "CSRF_INVALID",
        "We could not verify this request. Reload the page and try again.",
        ErrorClass.Forbidden);

    public static ErrorEntry ReportNotFound { get; } = new(
        "REPORT_NOT_FOUND",
        "This report could not be found.",
        ErrorClass.NotFound);

    public static ErrorEntry TrackingNotFound { get; } = new(
        "TRACKING_NOT_FOUND",
        "No complaint found with this reference number.",
        ErrorClass.NotFound);

    public static ErrorEntry PageNotFound { get; } = new(
        "PAGE_NOT_FOUND",
        "Check the address or return to the home page.",
        ErrorClass.NotFound);

    public static ErrorEntry StatusConflict { get; } = new(
        "STATUS_CONFLICT",
        "This action is not available for the report's current status. Reload the report to see the latest update.",
        ErrorClass.Conflict);

    public static ErrorEntry AssignStatusConflict { get; } = new(
        "ASSIGN_STATUS_CONFLICT",
        "Only reported or assigned issues can be assigned or reassigned.",
        ErrorClass.Conflict);

    public static ErrorEntry RejectStatusConflict { get; } = new(
        "REJECT_STATUS_CONFLICT",
        "Only a report awaiting review can be rejected.",
        ErrorClass.Conflict);

    public static ErrorEntry RepairEvidenceRequired { get; } = new(
        "REPAIR_EVIDENCE_REQUIRED",
        "Repair evidence is required before confirmation.",
        ErrorClass.Conflict);

    public static ErrorEntry OfficerHasActiveWork { get; } = new(
        "OFFICER_HAS_ACTIVE_WORK",
        "This officer has active reports. Complete or reassign their work before disabling the account.",
        ErrorClass.Conflict);

    public static ErrorEntry SupportInactive { get; } = new(
        "SUPPORT_INACTIVE",
        "Only active issues can receive support.",
        ErrorClass.Conflict);

    public static ErrorEntry ValidationFailed { get; } = new(
        "VALIDATION_FAILED",
        "Check the highlighted fields.",
        ErrorClass.Validation);

    public static ErrorEntry ReportDetailsInvalid { get; } = new(
        "REPORT_DETAILS_INVALID",
        "Check the report details and location.",
        ErrorClass.Validation);

    public static ErrorEntry CategoryInvalid { get; } = new(
        "CATEGORY_INVALID",
        "Choose a valid category.",
        ErrorClass.Validation);

    public static ErrorEntry LinkInvalid { get; } = new(
        "LINK_INVALID",
        "Choose an active report of the same issue within 150 metres.",
        ErrorClass.Validation);

    public static ErrorEntry PhotoMissing { get; } = new(
        "PHOTO_MISSING",
        "Add a PNG or JPEG photograph.",
        ErrorClass.Validation);

    public static ErrorEntry PhotoTooLarge { get; } = new(
        "PHOTO_TOO_LARGE",
        "Choose an image smaller than 5 MB.",
        ErrorClass.Validation);

    public static ErrorEntry PhotoNotAnImage { get; } = new(
        "PHOTO_NOT_AN_IMAGE",
        "Choose a valid PNG or JPEG image.",
        ErrorClass.Validation);

    public static ErrorEntry PhotoFormatUnsupported { get; } = new(
        "PHOTO_FORMAT_UNSUPPORTED",
        "Only PNG and JPEG images are accepted.",
        ErrorClass.Validation);

    public static ErrorEntry PhotoDimensionsExceeded { get; } = new(
        "PHOTO_DIMENSIONS_EXCEEDED",
        "Use an image up to 5,000 pixels per side and 12 megapixels.",
        ErrorClass.Validation);

    public static ErrorEntry PhotoUnreadable { get; } = new(
        "PHOTO_UNREADABLE",
        "We could not read this image. Choose a PNG or JPEG.",
        ErrorClass.Validation);

    public static ErrorEntry NoteRequiredReason { get; } = new(
        "NOTE_REQUIRED_REASON",
        "Add a reason or update between 5 and 1,000 characters.",
        ErrorClass.Validation);

    public static ErrorEntry NoteRequiredUpdate { get; } = new(
        "NOTE_REQUIRED_UPDATE",
        "Add an update between 5 and 1,000 characters.",
        ErrorClass.Validation);

    public static ErrorEntry DepartmentInvalid { get; } = new(
        "DEPARTMENT_INVALID",
        "Choose an enabled department.",
        ErrorClass.Validation);

    public static ErrorEntry OfficerInvalid { get; } = new(
        "OFFICER_INVALID",
        "Choose an enabled officer from the selected department.",
        ErrorClass.Validation);

    public static ErrorEntry OfficerUnknown { get; } = new(
        "OFFICER_UNKNOWN",
        "Choose a valid officer.",
        ErrorClass.Validation);

    public static ErrorEntry SupportOwn { get; } = new(
        "SUPPORT_OWN",
        "You are already the reporter of this issue.",
        ErrorClass.Validation);

    public static ErrorEntry PageInvalid { get; } = new(
        "PAGE_INVALID",
        "Choose a valid page.",
        ErrorClass.Validation);

    public static ErrorEntry StatusFilterInvalid { get; } = new(
        "STATUS_FILTER_INVALID",
        "Choose a valid status filter.",
        ErrorClass.Validation);

    public static ErrorEntry AreaInvalid { get; } = new(
        "AREA_INVALID",
        "Choose a valid location and area.",
        ErrorClass.Validation);

    public static ErrorEntry MalformedRequest { get; } = new(
        "MALFORMED_REQUEST",
        "The request could not be understood.",
        ErrorClass.Validation);

    public static ErrorEntry EditNotAllowed { get; } = new(
        "EDIT_NOT_ALLOWED",
        "Submitted reports cannot be edited. Delete the report and submit a new one.",
        ErrorClass.NotAllowedMethod);

    public static ErrorEntry PayloadTooLarge { get; } = new(
        "PAYLOAD_TOO_LARGE",
        "Choose an image smaller than 5 MB.",
        ErrorClass.TooLarge);

    public static ErrorEntry ServiceUnavailable { get; } = new(
        "SERVICE_UNAVAILABLE",
        "We could not save or load your information. Please try again shortly.",
        ErrorClass.Unavailable);

    public static ErrorEntry InternalError { get; } = new(
        "INTERNAL_ERROR",
        "Please try again in a moment.",
        ErrorClass.Internal);

    /// <summary>Every catalogue entry, in TRD 8.4 table order.</summary>
    public static IReadOnlyList<ErrorEntry> All { get; } =
    [
        AuthRequired,
        InvalidCredentials,
        RoleNotAllowed,
        ReportNotAvailable,
        CsrfInvalid,
        ReportNotFound,
        TrackingNotFound,
        PageNotFound,
        StatusConflict,
        AssignStatusConflict,
        RejectStatusConflict,
        RepairEvidenceRequired,
        OfficerHasActiveWork,
        SupportInactive,
        ValidationFailed,
        ReportDetailsInvalid,
        CategoryInvalid,
        LinkInvalid,
        PhotoMissing,
        PhotoTooLarge,
        PhotoNotAnImage,
        PhotoFormatUnsupported,
        PhotoDimensionsExceeded,
        PhotoUnreadable,
        NoteRequiredReason,
        NoteRequiredUpdate,
        DepartmentInvalid,
        OfficerInvalid,
        OfficerUnknown,
        SupportOwn,
        PageInvalid,
        StatusFilterInvalid,
        AreaInvalid,
        MalformedRequest,
        EditNotAllowed,
        PayloadTooLarge,
        ServiceUnavailable,
        InternalError,
    ];

    private static readonly Dictionary<string, ErrorEntry> _byCode =
        All.ToDictionary(entry => entry.Code.Value, StringComparer.Ordinal);

    public static bool TryGet(ErrorCode code, out ErrorEntry entry) =>
        _byCode.TryGetValue(code.Value, out entry!);

    public static ErrorEntry GetRequired(ErrorCode code) =>
        TryGet(code, out var entry)
            ? entry
            : throw new ArgumentException($"Unknown error code '{code.Value}'.", nameof(code));
}
