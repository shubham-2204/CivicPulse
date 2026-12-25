using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain.Exceptions;

public sealed class ConflictException : AppException
{
    public ConflictException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
