using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.UnitTests.Domain;

/// <summary>Every TRD 8.4 catalogue row has English text and an error class; the set equals the table.</summary>
public sealed class ErrorCodesTests
{
    // Exact codes and English details from TRD 8.4. Classes from TRD 6.3 / HTTP mapping (TA-09 included).
    private static readonly (string Code, string Detail, ErrorClass Class)[] _catalogue =
    [
        ("AUTH_REQUIRED", "Your session has expired. Please sign in again.", ErrorClass.Unauthenticated),
        ("INVALID_CREDENTIALS", "Email or password is incorrect.", ErrorClass.Unauthenticated),
        ("ROLE_NOT_ALLOWED", "Use the workspace assigned to your account.", ErrorClass.Forbidden),
        ("REPORT_NOT_AVAILABLE", "This report is not available to your account.", ErrorClass.Forbidden),
        ("CSRF_INVALID", "We could not verify this request. Reload the page and try again.", ErrorClass.Forbidden),
        ("REPORT_NOT_FOUND", "This report could not be found.", ErrorClass.NotFound),
        ("TRACKING_NOT_FOUND", "No complaint found with this reference number.", ErrorClass.NotFound),
        ("PAGE_NOT_FOUND", "Check the address or return to the home page.", ErrorClass.NotFound),
        ("STATUS_CONFLICT", "This action is not available for the report's current status. Reload the report to see the latest update.", ErrorClass.Conflict),
        ("ASSIGN_STATUS_CONFLICT", "Only reported or assigned issues can be assigned or reassigned.", ErrorClass.Conflict),
        ("REJECT_STATUS_CONFLICT", "Only a report awaiting review can be rejected.", ErrorClass.Conflict),
        ("REPAIR_EVIDENCE_REQUIRED", "Repair evidence is required before confirmation.", ErrorClass.Conflict),
        ("OFFICER_HAS_ACTIVE_WORK", "This officer has active reports. Complete or reassign their work before disabling the account.", ErrorClass.Conflict),
        ("SUPPORT_INACTIVE", "Only active issues can receive support.", ErrorClass.Conflict),
        ("VALIDATION_FAILED", "Check the highlighted fields.", ErrorClass.Validation),
        ("REPORT_DETAILS_INVALID", "Check the report details and location.", ErrorClass.Validation),
        ("CATEGORY_INVALID", "Choose a valid category.", ErrorClass.Validation),
        ("LINK_INVALID", "Choose an active report of the same issue within 150 metres.", ErrorClass.Validation),
        ("PHOTO_MISSING", "Add a PNG or JPEG photograph.", ErrorClass.Validation),
        ("PHOTO_TOO_LARGE", "Choose an image smaller than 5 MB.", ErrorClass.Validation),
        ("PHOTO_NOT_AN_IMAGE", "Choose a valid PNG or JPEG image.", ErrorClass.Validation),
        ("PHOTO_FORMAT_UNSUPPORTED", "Only PNG and JPEG images are accepted.", ErrorClass.Validation),
        ("PHOTO_DIMENSIONS_EXCEEDED", "Use an image up to 5,000 pixels per side and 12 megapixels.", ErrorClass.Validation),
        ("PHOTO_UNREADABLE", "We could not read this image. Choose a PNG or JPEG.", ErrorClass.Validation),
        ("NOTE_REQUIRED_REASON", "Add a reason or update between 5 and 1,000 characters.", ErrorClass.Validation),
        ("NOTE_REQUIRED_UPDATE", "Add an update between 5 and 1,000 characters.", ErrorClass.Validation),
        ("DEPARTMENT_INVALID", "Choose an enabled department.", ErrorClass.Validation),
        ("OFFICER_INVALID", "Choose an enabled officer from the selected department.", ErrorClass.Validation),
        ("OFFICER_UNKNOWN", "Choose a valid officer.", ErrorClass.Validation),
        ("SUPPORT_OWN", "You are already the reporter of this issue.", ErrorClass.Validation),
        ("PAGE_INVALID", "Choose a valid page.", ErrorClass.Validation),
        ("STATUS_FILTER_INVALID", "Choose a valid status filter.", ErrorClass.Validation),
        ("AREA_INVALID", "Choose a valid location and area.", ErrorClass.Validation),
        ("MALFORMED_REQUEST", "The request could not be understood.", ErrorClass.Validation),
        ("EDIT_NOT_ALLOWED", "Submitted reports cannot be edited. Delete the report and submit a new one.", ErrorClass.NotAllowedMethod),
        ("PAYLOAD_TOO_LARGE", "Choose an image smaller than 5 MB.", ErrorClass.TooLarge),
        ("SERVICE_UNAVAILABLE", "We could not save or load your information. Please try again shortly.", ErrorClass.Unavailable),
        ("INTERNAL_ERROR", "Please try again in a moment.", ErrorClass.Internal),
    ];

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void All_EqualsTheTrdCatalogueSet()
    {
        Assert.Equal(_catalogue.Length, ErrorCodes.All.Count);

        var expectedCodes = _catalogue.Select(row => row.Code).ToHashSet(StringComparer.Ordinal);
        var actualCodes = ErrorCodes.All.Select(entry => entry.Code.Value).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(expectedCodes, actualCodes);
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void EveryCode_HasEnglishTextAndErrorClass()
    {
        Assert.All(
            ErrorCodes.All,
            entry =>
            {
                Assert.False(string.IsNullOrWhiteSpace(entry.Code.Value));
                Assert.False(string.IsNullOrWhiteSpace(entry.EnglishDetail));
                Assert.True(Enum.IsDefined(entry.Class));
            });
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void EveryRow_MatchesTrdDetailAndClass()
    {
        Assert.All(
            _catalogue,
            row =>
            {
                Assert.True(ErrorCodes.TryGet(new ErrorCode(row.Code), out var entry));
                Assert.Equal(row.Detail, entry.EnglishDetail);
                Assert.Equal(row.Class, entry.Class);
            });
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void All_HasUniqueCodes()
    {
        Assert.Equal(ErrorCodes.All.Count, ErrorCodes.All.Select(e => e.Code.Value).Distinct().Count());
    }

    [Fact]
    [Trait("Req", "TA-09")]
    public void Ta09_Classifications_MatchRecordedChoices()
    {
        Assert.Equal(ErrorClass.Validation, ErrorCodes.SupportOwn.Class);
        Assert.Equal(ErrorClass.Conflict, ErrorCodes.SupportInactive.Class);
        Assert.Equal(ErrorClass.Validation, ErrorCodes.OfficerInvalid.Class);
        Assert.Equal(ErrorClass.Validation, ErrorCodes.OfficerUnknown.Class);
        Assert.Equal(ErrorClass.Forbidden, ErrorCodes.CsrfInvalid.Class);
        Assert.Equal(ErrorClass.NotAllowedMethod, ErrorCodes.EditNotAllowed.Class);
    }

    [Fact]
    [Trait("Req", "TRD-6.3")]
    public void ErrorEntry_ConvertsToErrorCode_ForExceptions()
    {
        AppException exception = new ForbiddenException(ErrorCodes.CsrfInvalid);

        Assert.Equal(ErrorCodes.CsrfInvalid.Code, exception.ErrorCode);
        Assert.Equal("CSRF_INVALID", exception.ErrorCode.Value);
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void GetRequired_UnknownCode_Throws()
    {
        Assert.Throws<ArgumentException>(() => ErrorCodes.GetRequired(new ErrorCode("NOT_A_REAL_CODE")));
    }

    [Fact]
    [Trait("Req", "NFR-MNT-05")]
    public void GetRequired_ReturnsTheCatalogueEnglishDetail()
    {
        Assert.Equal(
            ErrorCodes.InvalidCredentials.EnglishDetail,
            ErrorCodes.GetRequired(ErrorCodes.InvalidCredentials).EnglishDetail);
    }

    [Fact]
    [Trait("Req", "TRD-6.3")]
    public void GetRequired_ReturnsTheCatalogueClass()
    {
        Assert.Equal(ErrorClass.TooLarge, ErrorCodes.GetRequired(ErrorCodes.PayloadTooLarge).Class);
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void GetRequired_CoversEveryCatalogueCode()
    {
        Assert.All(
            ErrorCodes.All,
            entry => Assert.Equal(entry.EnglishDetail, ErrorCodes.GetRequired(entry.Code).EnglishDetail));
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void GetRequired_UnknownCatalogueCode_Throws()
    {
        Assert.Throws<ArgumentException>(() => ErrorCodes.GetRequired(new ErrorCode("UNKNOWN")));
    }
}
