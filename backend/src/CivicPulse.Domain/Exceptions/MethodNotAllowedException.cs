using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain.Exceptions;

/// <summary>Maps to HTTP 405 (ErrorClass.NotAllowedMethod).</summary>
public sealed class MethodNotAllowedException : AppException
{
    public MethodNotAllowedException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
