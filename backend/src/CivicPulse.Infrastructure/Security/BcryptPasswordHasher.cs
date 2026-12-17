using CivicPulse.Application.Security;

namespace CivicPulse.Infrastructure.Security;

/// <summary>
/// BCrypt.Net-Next standard mode (TRD §10.6, TD-15). Production work factor 12; tests may use 4.
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    public const int ProductionWorkFactor = 12;
    public const int FastTestWorkFactor = 4;

    private readonly int _workFactor;

    public BcryptPasswordHasher()
        : this(ProductionWorkFactor)
    {
    }

    public BcryptPasswordHasher(int workFactor)
    {
        if (workFactor is < 4 or > 31)
        {
            throw new ArgumentOutOfRangeException(nameof(workFactor), workFactor, "BCrypt work factor must be 4–31.");
        }

        _workFactor = workFactor;
    }

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        return BCrypt.Net.BCrypt.HashPassword(password, _workFactor);
    }

    public bool Verify(string password, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        ArgumentException.ThrowIfNullOrEmpty(passwordHash);

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }
}
