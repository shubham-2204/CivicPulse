namespace CivicPulse.Domain.Errors;

/// <summary>One row of the TRD 8.4 error catalogue: stable code, English detail, and error class.</summary>
public sealed class ErrorEntry
{
    public ErrorEntry(string code, string englishDetail, ErrorClass errorClass)
    {
        Code = new ErrorCode(code);
        EnglishDetail = englishDetail;
        Class = errorClass;
    }

    public ErrorCode Code { get; }

    public string EnglishDetail { get; }

    public ErrorClass Class { get; }

    public static implicit operator ErrorCode(ErrorEntry entry) => entry.Code;
}
