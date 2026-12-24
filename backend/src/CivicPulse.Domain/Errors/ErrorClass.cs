namespace CivicPulse.Domain.Errors;

/// <summary>
/// Classification of an application error. The Api maps each class to an HTTP status (TRD 6.3, 8.4).
/// Domain holds no HTTP concepts.
/// </summary>
public enum ErrorClass
{
    Validation,
    Forbidden,
    NotFound,
    Conflict,
    NotAllowedMethod,
    TooLarge,
    Unauthenticated,
    Unavailable,
    Internal,
}
