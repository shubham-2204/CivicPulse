namespace CivicPulse.Application.Security;

/// <summary>Hash and verify passwords.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}
