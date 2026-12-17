namespace CivicPulse.Domain;

public sealed class ConflictException : AppException
{
    public ConflictException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
