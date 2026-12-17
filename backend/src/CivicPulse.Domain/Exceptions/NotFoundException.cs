namespace CivicPulse.Domain;

public sealed class NotFoundException : AppException
{
    public NotFoundException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
