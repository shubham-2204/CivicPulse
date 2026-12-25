using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain.Exceptions;

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
