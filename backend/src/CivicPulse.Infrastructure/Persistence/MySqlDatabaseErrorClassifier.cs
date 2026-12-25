using CivicPulse.Application.Persistence;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>MySQL implementation of <see cref="IDatabaseErrorClassifier"/>.</summary>
public sealed class MySqlDatabaseErrorClassifier : IDatabaseErrorClassifier
{
    public bool IsUniqueConstraintViolation(Exception exception, string constraintName)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentException.ThrowIfNullOrWhiteSpace(constraintName);

        return MySqlErrorNumbers.IsDuplicateKeyOnConstraint(exception, constraintName);
    }
}
