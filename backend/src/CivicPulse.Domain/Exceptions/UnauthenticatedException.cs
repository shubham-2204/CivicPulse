namespace CivicPulse.Domain;

public sealed class UnauthenticatedException : AppException
{
    public UnauthenticatedException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
