using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain.Exceptions;

/// <summary>Base of every Domain failure that the Api maps to a problem-details response.</summary>
public abstract class AppException : Exception
{
    protected AppException(ErrorCode errorCode)
        : base(errorCode.Value)
    {
        ErrorCode = errorCode;
    }

    public ErrorCode ErrorCode { get; }
}
