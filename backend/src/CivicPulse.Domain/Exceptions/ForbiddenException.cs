namespace CivicPulse.Domain;

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
