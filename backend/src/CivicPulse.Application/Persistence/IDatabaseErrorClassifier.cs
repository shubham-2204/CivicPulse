namespace CivicPulse.Application.Persistence;

/// <summary>
/// Classifies provider-specific database exceptions without leaking driver types into Application (DBO-01).
/// </summary>
public interface IDatabaseErrorClassifier
{
    bool IsUniqueConstraintViolation(Exception exception, string constraintName);
}
