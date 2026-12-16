using System.Security.Cryptography;

namespace CivicPulse.Domain;

/// <summary>Production <see cref="IRandomSource"/> backed by <see cref="RandomNumberGenerator"/>.</summary>
public sealed class CryptoRandomSource : IRandomSource
{
    public void Fill(Span<byte> destination) => RandomNumberGenerator.Fill(destination);
}
