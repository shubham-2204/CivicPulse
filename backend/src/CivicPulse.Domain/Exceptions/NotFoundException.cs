using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain.Exceptions;

public sealed class NotFoundException : AppException
{
    public NotFoundException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
