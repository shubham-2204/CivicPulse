namespace CivicPulse.Application.Security;

/// <summary>Hash and verify passwords (TRD §10.6, TD-15).</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}
