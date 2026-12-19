using CivicPulse.Application.Persistence;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>MySQL implementation of <see cref="IDatabaseErrorClassifier"/> (TRD §22.3, §33.7 DBO-01).</summary>
public sealed class MySqlDatabaseErrorClassifier : IDatabaseErrorClassifier
{
    public bool IsUniqueConstraintViolation(Exception exception, string constraintName)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentException.ThrowIfNullOrWhiteSpace(constraintName);

        return MySqlErrorNumbers.IsDuplicateKeyOnConstraint(exception, constraintName);
    }
}
