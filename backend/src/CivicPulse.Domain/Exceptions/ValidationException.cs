using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain.Exceptions;

public sealed class ValidationException : AppException
{
    public ValidationException(ErrorCode errorCode)
        : this(errorCode, null)
    {
    }

    public ValidationException(ErrorCode errorCode, IReadOnlyDictionary<string, string[]>? errors)
        : base(errorCode)
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
