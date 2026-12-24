using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain.Exceptions;

public sealed class UnauthenticatedException : AppException
{
    public UnauthenticatedException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
