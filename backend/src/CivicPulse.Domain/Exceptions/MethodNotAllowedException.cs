namespace CivicPulse.Domain;

/// <summary>Maps to HTTP 405 (ErrorClass.NotAllowedMethod).</summary>
public sealed class MethodNotAllowedException : AppException
{
    public MethodNotAllowedException(ErrorCode errorCode)
        : base(errorCode)
    {
    }
}
